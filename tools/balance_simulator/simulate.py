#!/usr/bin/env python3
"""
Deterministic, simplified Python balance simulator inspired by
src/CostOfStaying.Domain/Match.cs. It is not an implementation-level mirror;
the regression tests cover Python behavior only and do not prove C# parity.

This is a DESIGN TOOL — outputs are hypotheses, not VERIFIED performance.
"""

import argparse
import json
import math
import pathlib
import random

ROOT = pathlib.Path(__file__).resolve().parents[2]
PRESETS_PATH = pathlib.Path(__file__).with_name("presets.json")

# Canonical outcome labels emitted by MatchSim. Sweeps report zero-count
# categories too, so small samples do not hide plausible outcomes.
MATCH_OUTCOMES = (
    "CollectiveSurrender",
    "MutualCollapse",
    "LastSurvivor",
    "Draw",
    "TimeLimit",
)

# Keep this contract aligned with MatchConfig.CreateValidatedSnapshot().
# tickHz is simulator-specific; hintCooldownSeconds defaults to the Domain value.
_PRESET_FIELDS = {
    "startingVitality": ("positive", float),
    "baseDecayPerSecond": ("non_negative", float),
    "collapseDecayIncreasePerSecond": ("non_negative", float),
    "collapseIntervalSeconds": ("positive", float),
    "collapseIntervalThreeAliveSeconds": ("positive", float),
    "debuffDurationSeconds": ("positive", float),
    "debuffDecayBonusPerSecond": ("non_negative", float),
    "transferCooldownSeconds": ("non_negative", float),
    "maxActiveDebuffs": ("non_negative_int", int),
    "transferRangeMeters": ("non_negative", float),
    "voteDurationSeconds": ("positive", float),
    "matchTimeLimitSeconds": ("positive", float),
    "playerCount": ("positive_int", int),
    "tickHz": ("positive", float),
    "hintCooldownSeconds": ("non_negative", float),
}
_OPTIONAL_PRESET_FIELDS = {"hintCooldownSeconds", "note"}


def validate_presets(raw_presets):
    """Validate every named preset before it can reach the simulator."""
    if not isinstance(raw_presets, dict):
        raise TypeError("presets.json must contain a JSON object")
    if not raw_presets:
        raise ValueError("presets.json must contain at least one preset")

    validated = {}
    for preset_name, raw_config in raw_presets.items():
        if not isinstance(preset_name, str):
            raise TypeError("preset names must be strings")
        if not preset_name.strip():
            raise ValueError("preset names must be non-empty strings")
        if not isinstance(raw_config, dict):
            raise TypeError(f"preset '{preset_name}' must be a JSON object")

        missing = set(_PRESET_FIELDS) - _OPTIONAL_PRESET_FIELDS - set(raw_config)
        unknown = set(raw_config) - set(_PRESET_FIELDS) - {"note"}
        if missing:
            raise ValueError(
                f"preset '{preset_name}' is missing fields: {', '.join(sorted(missing))}"
            )
        if unknown:
            raise ValueError(
                f"preset '{preset_name}' has unknown fields: {', '.join(sorted(unknown))}"
            )
        if "note" in raw_config and not isinstance(raw_config["note"], str):
            raise TypeError(f"preset '{preset_name}' field 'note' must be a string")

        config = dict(raw_config)
        config.setdefault("hintCooldownSeconds", 15.0)
        for field, (kind, expected_type) in _PRESET_FIELDS.items():
            value = config[field]
            if isinstance(value, bool) or not isinstance(value, (int, float)):
                raise TypeError(
                    f"preset '{preset_name}' field '{field}' must be numeric"
                )
            if not math.isfinite(value):
                raise ValueError(
                    f"preset '{preset_name}' field '{field}' must be finite"
                )
            if kind == "positive" and value <= 0:
                raise ValueError(
                    f"preset '{preset_name}' field '{field}' must be positive"
                )
            if kind == "non_negative" and value < 0:
                raise ValueError(
                    f"preset '{preset_name}' field '{field}' must be non-negative"
                )
            if kind in {"positive_int", "non_negative_int"}:
                if not isinstance(value, int):
                    raise ValueError(
                        f"preset '{preset_name}' field '{field}' must be an integer"
                    )
                if kind == "positive_int" and value <= 0:
                    raise ValueError(
                        f"preset '{preset_name}' field '{field}' must be positive"
                    )
                if kind == "non_negative_int" and value < 0:
                    raise ValueError(
                        f"preset '{preset_name}' field '{field}' must be non-negative"
                    )
        validated[preset_name] = config
    return validated


with open(PRESETS_PATH, encoding="utf-8") as f:
    PRESETS = validate_presets(json.load(f))

# ---------------------------------------------------------------------------
# Simplified balance model (not a drop-in Domain implementation)
# ---------------------------------------------------------------------------


class Player:
    def __init__(self, pid, cfg, now, initial_alive):
        self.id = pid
        self.state = "Alive"
        self.vitality = cfg["startingVitality"]
        self.base_decay = cfg["baseDecayPerSecond"]
        self.debuffs = []  # list of dict {id, bonus, remaining, transferable}
        self.betrayal = 0
        self.last_transfer_at = float("-inf")
        self.next_collapse_at = now + current_interval(cfg, initial_alive)
        self.last_interval = current_interval(cfg, initial_alive)

    def total_decay(self):
        return self.base_decay + sum(d["bonus"] for d in self.debuffs)

    def last_transferable(self):
        for d in reversed(self.debuffs):
            if d["transferable"]:
                return d
        return None


def current_interval(cfg, alive):
    return (
        cfg["collapseIntervalThreeAliveSeconds"]
        if alive == 3
        else cfg["collapseIntervalSeconds"]
    )


class MatchSim:
    def __init__(self, cfg, seed=0):
        self.cfg = cfg
        self.now = 0.0
        initial_alive = cfg["playerCount"]
        self.players = {
            f"P{i}": Player(f"P{i}", cfg, self.now, initial_alive)
            for i in range(initial_alive)
        }
        self.started_at = 0.0
        self.vote_open = False
        self.vote_opened_at = None
        self.vote_deadline = None
        self.votes = {}
        self.vote_has_opened = False
        # RULE-03 guard: the vote opens when the alive count reaches three,
        # which requires at least one death. A match that starts with three
        # alive players never "reaches" three and must not open the vote at t=0.
        self.death_count = 0
        self.outcome = None
        self.winner = None
        self.events = []
        self.rng = random.Random(seed)
        self.processed_req = set()

    def alive_count(self):
        return sum(1 for p in self.players.values() if p.state == "Alive")

    def tick(self, dt):
        if self.outcome:
            return
        if not math.isfinite(dt) or dt <= 0:
            return
        alive_before_tick = self.alive_count()
        self.now += dt

        # 1) vitality drain + debuff expiry. Split long ticks at each
        # expiry boundary so an effect contributes only while it is active.
        for p in self.players.values():
            if p.state != "Alive":
                continue
            remaining = dt
            while remaining > 0:
                p.debuffs = [d for d in p.debuffs if d["remaining"] > 0]
                segment = min([remaining] + [d["remaining"] for d in p.debuffs])
                if not math.isfinite(segment) or segment <= 0:
                    break
                p.vitality = max(0.0, p.vitality - p.total_decay() * segment)
                for debuff in p.debuffs:
                    debuff["remaining"] -= segment
                remaining = max(0.0, remaining - segment)
            p.debuffs = [d for d in p.debuffs if d["remaining"] > 0]

        # 2) death -> spirit
        for p in self.players.values():
            if p.state == "Alive" and p.vitality <= 0:
                p.state = "Spirit"
                p.vitality = 0
                self.death_count += 1
                self.events.append((self.now, "died", p.id))

        # 3) collapse
        if not self.outcome:
            for p in list(self.players.values()):
                if p.state != "Alive":
                    continue
                if self.now >= p.next_collapse_at - 1e-9:
                    p.base_decay += self.cfg["collapseDecayIncreasePerSecond"]
                    if len(p.debuffs) < self.cfg["maxActiveDebuffs"]:
                        p.debuffs.append(
                            {
                                "id": f"collapse-{self.now:.1f}-{p.id}",
                                "bonus": self.cfg["debuffDecayBonusPerSecond"],
                                "remaining": self.cfg["debuffDurationSeconds"],
                                "transferable": True,
                            }
                        )
                    iv = current_interval(self.cfg, self.alive_count())
                    p.next_collapse_at = self.now + iv
                    p.last_interval = iv
                    self.events.append((self.now, "collapse", p.id))

        # 4) Reschedule remaining collapses immediately after roster changes,
        # matching the Domain tick order before vote timeout/open and end checks.
        if self.alive_count() != alive_before_tick:
            self.reschedule_after_death()

        # 5) vote timeout
        if (
            self.vote_open
            and self.vote_deadline is not None
            and self.now >= self.vote_deadline
        ):
            self._close_vote()

        # 6) maybe open vote
        if (
            not self.vote_open
            and not self.vote_has_opened
            and self.death_count > 0
            and self.alive_count() == 3
        ):
            self._open_vote()

        # 7) end conditions
        self._evaluate_end()

    def _open_vote(self):
        self.vote_open = True
        self.vote_has_opened = True
        self.vote_opened_at = self.now
        self.vote_deadline = self.now + self.cfg["voteDurationSeconds"]
        self.votes = {
            pid: "Abstain" for pid, p in self.players.items() if p.state == "Alive"
        }
        self.events.append((self.now, "vote_open", None))

    def _close_vote(self):
        unanimous = len(self.votes) > 0 and all(v == "Yes" for v in self.votes.values())
        self.events.append(
            (self.now, "vote_close", "unanimous" if unanimous else "not unanimous")
        )
        if unanimous:
            self.outcome = "CollectiveSurrender"
            self.winner = None
            self.vote_open = False
            return
        self.vote_open = False
        self.votes = {}
        self.vote_opened_at = None
        self.vote_deadline = None
        # reschedule to 3-alive interval
        new_iv = current_interval(self.cfg, self.alive_count())
        for p in self.players.values():
            if p.state == "Alive":
                old_iv = p.last_interval
                remaining = p.next_collapse_at - self.now
                ratio = max(0.0, min(1.0, remaining / old_iv if old_iv else 1))
                p.next_collapse_at = self.now + ratio * new_iv
                p.last_interval = new_iv

    def cast_vote(self, pid, choice):
        if self.outcome or not self.vote_open or pid not in self.votes:
            return False
        if choice not in ("Yes", "No", "Abstain"):
            return False
        if self.vote_deadline is not None and self.now >= self.vote_deadline:
            self._close_vote()
            return False
        self.votes[pid] = choice
        if self.votes and all(v == "Yes" for v in self.votes.values()):
            self._close_vote()
        return True

    def _evaluate_end(self):
        if self.outcome:
            return
        alive = [p for p in self.players.values() if p.state == "Alive"]
        has_death = any(p.state in ("Spirit", "Dead") for p in self.players.values())
        if len(alive) == 0 and has_death:
            self.outcome = "MutualCollapse"
            self.winner = None
            return
        if len(alive) == 1 and has_death:
            self.outcome = "LastSurvivor"
            self.winner = alive[0].id
            return
        if (
            alive
            and self.now - self.started_at >= self.cfg["matchTimeLimitSeconds"] - 1e-9
        ):
            max_v = max(p.vitality for p in alive)
            top = [p for p in alive if abs(p.vitality - max_v) < 1e-9]
            if len(top) > 1:
                self.outcome = "Draw"
                self.winner = None
            else:
                self.outcome = "TimeLimit"
                self.winner = top[0].id
            return

    def try_transfer(self, src_id, tgt_id, distance, req_id):
        if self.outcome:
            return "RejectedMatchNotActive"
        if not math.isfinite(distance) or distance < 0:
            return "RejectedInvalidDistance"
        if req_id and req_id in self.processed_req:
            return "RejectedDuplicate"
        if src_id == tgt_id:
            return "RejectedSelf"
        if src_id not in self.players or tgt_id not in self.players:
            return "RejectedNotAlive"
        src = self.players[src_id]
        tgt = self.players[tgt_id]
        if src.state != "Alive" or tgt.state != "Alive":
            return "RejectedNotAlive"
        cand = src.last_transferable()
        if not cand:
            return "RejectedNoDebuff"
        if distance > self.cfg["transferRangeMeters"] + 1e-9:
            return "RejectedOutOfRange"
        if self.now - src.last_transfer_at < self.cfg["transferCooldownSeconds"] - 1e-9:
            return "RejectedCooldown"
        if len(tgt.debuffs) >= self.cfg["maxActiveDebuffs"]:
            return "RejectedTargetFull"
        # atomic move
        src.debuffs.remove(cand)
        # preserve remaining
        tgt.debuffs.append(
            {
                "id": cand["id"],
                "bonus": cand["bonus"],
                "remaining": cand["remaining"],
                "transferable": cand["transferable"],
            }
        )
        src.betrayal += 1
        src.last_transfer_at = self.now
        if req_id:
            self.processed_req.add(req_id)
        self.events.append((self.now, "transfer", f"{src_id}->{tgt_id} {cand['id']}"))
        return "Success"

    # Reschedule helper mirroring C# after alive change
    def reschedule_after_death(self):
        new_iv = current_interval(self.cfg, self.alive_count())
        for p in self.players.values():
            if p.state != "Alive":
                continue
            old_iv = p.last_interval
            if old_iv <= 0:
                p.next_collapse_at = self.now + new_iv
                p.last_interval = new_iv
                continue
            remaining = p.next_collapse_at - self.now
            ratio = max(0.0, min(1.0, remaining / old_iv))
            p.next_collapse_at = self.now + ratio * new_iv
            p.last_interval = new_iv


def run_match(cfg, seed=0, random_transfers=True, random_votes=True):
    m = MatchSim(cfg, seed)
    dt = 1.0 / cfg["tickHz"]
    # Simulate up to time limit + vote
    max_steps = int((cfg["matchTimeLimitSeconds"] + 60) * cfg["tickHz"]) + 1000
    transfer_counter = 0

    for step in range(max_steps):
        # Random transfer attempts (server validates everything)
        if random_transfers and m.rng.random() < 0.08:  # ~8% per tick
            alive_ids = [
                pid
                for pid, p in m.players.items()
                if p.state == "Alive" and p.last_transferable()
            ]
            if len(alive_ids) >= 2:
                src = m.rng.choice(alive_ids)
                # pick different alive target
                candidates = [
                    pid
                    for pid in m.players
                    if m.players[pid].state == "Alive" and pid != src
                ]
                if candidates:
                    tgt = m.rng.choice(candidates)
                    dist = m.rng.uniform(0.5, 3.0)
                    req = f"req-{transfer_counter}"
                    transfer_counter += 1
                    m.try_transfer(src, tgt, dist, req)

        # Random vote choices when vote open
        if random_votes and m.vote_open:
            for pid in list(m.votes.keys()):
                if m.votes[pid] == "Abstain" and m.rng.random() < 0.3:
                    # 70% Yes bias for testing unanimous path
                    choice = "Yes" if m.rng.random() < 0.7 else "No"
                    m.cast_vote(pid, choice)

        m.tick(dt)

        if m.outcome:
            break

    return m


def main():
    ap = argparse.ArgumentParser(description="CostOfStaying balance simulator")
    ap.add_argument("--preset", default="default", choices=list(PRESETS.keys()))
    ap.add_argument("--seed", type=int, default=42)
    ap.add_argument("--json", action="store_true", help="output machine-readable JSON")
    ap.add_argument(
        "--no-random", action="store_true", help="disable random transfers/votes"
    )
    args = ap.parse_args()

    cfg = PRESETS[args.preset]
    m = run_match(
        cfg,
        seed=args.seed,
        random_transfers=not args.no_random,
        random_votes=not args.no_random,
    )

    duration = m.now
    alive = [
        (pid, p.vitality, p.betrayal, len(p.debuffs), p.state)
        for pid, p in m.players.items()
    ]
    summary = {
        "preset": args.preset,
        "seed": args.seed,
        "duration_seconds": round(duration, 2),
        "outcome": m.outcome,
        "winner": m.winner,
        "players": [
            {
                "id": pid,
                "vitality": round(v, 2),
                "betrayal": b,
                "debuffs": d,
                "state": s,
            }
            for pid, v, b, d, s in alive
        ],
        "events": len(m.events),
        "transfers": sum(1 for _, k, _ in m.events if k == "transfer"),
        "collapses": sum(1 for _, k, _ in m.events if k == "collapse"),
    }

    if args.json:
        print(json.dumps(summary, ensure_ascii=False, indent=2))
    else:
        print(f"Preset: {args.preset}  Seed: {args.seed}")
        print(f"Duration: {duration:.1f}s  Outcome: {m.outcome}  Winner: {m.winner}")
        print("Players:")
        for p in summary["players"]:
            print(
                f"  {p['id']}: vitality={p['vitality']} betrayal={p['betrayal']} debuffs={p['debuffs']} state={p['state']}"
            )
        print(
            f"Events: {len(m.events)} (transfers={summary['transfers']} collapses={summary['collapses']})"
        )
        if m.events:
            print("Last 10 events:")
            for t, k, d in m.events[-10:]:
                print(f"  {t:6.1f}s  {k}  {d}")


if __name__ == "__main__":
    main()
