#!/usr/bin/env python3
"""
Regression tests pinning the bot-voting policy of the Python simulator.
These tests prove simulator behavior only; they do not validate the policy as
a design decision and do not establish C# parity. See
docs/quality/BOT_VOTING_ASSUMPTIONS_2026-12-07.md (PROPOSED).
"""

from simulate import PRESETS, MatchSim, run_match


def make_config(player_count=4):
    cfg = dict(PRESETS["default"])
    cfg["playerCount"] = player_count
    cfg["collapseIntervalSeconds"] = 20.0
    cfg["collapseIntervalThreeAliveSeconds"] = 15.0
    cfg["baseDecayPerSecond"] = 0.1
    cfg["matchTimeLimitSeconds"] = 1200.0
    return cfg


def collect_cast_votes(cfg, seed, random_votes=True):
    original = MatchSim.cast_vote
    recorded = []

    def spy(self, pid, choice):
        recorded.append((pid, choice, self.votes.get(pid)))
        return original(self, pid, choice)

    MatchSim.cast_vote = spy
    try:
        match = run_match(cfg, seed, random_votes=random_votes)
    finally:
        MatchSim.cast_vote = original
    return match, recorded


def test_bot_votes_are_single_yes_or_no_from_abstain():
    for seed in (4, 7, 15):
        match, recorded = collect_cast_votes(make_config(), seed)
        for pid, choice, prior in recorded:
            assert choice in ("Yes", "No"), f"unexpected bot choice {choice!r}"
            assert prior == "Abstain", f"player {pid} was asked to vote twice"
        if match.outcome == "CollectiveSurrender":
            assert set(match.votes.values()) == {"Yes"}


def test_disabled_bot_votes_leave_all_abstain_and_never_surrender():
    for seed in range(6):
        match, recorded = collect_cast_votes(make_config(), seed, random_votes=False)
        assert recorded == [], "bot voting must not run when disabled"
        assert all(v == "Abstain" for v in match.votes.values())
        assert match.outcome != "CollectiveSurrender"


def test_collective_surrender_requires_unanimous_yes_close():
    # Exact-boundary vote timing (mirroring Domain Tick) shifts bot decision
    # sequences per seed; seed 7 deterministically exercises the unanimous path.
    match = run_match(make_config(), 7)
    assert match.outcome == "CollectiveSurrender"
    closes = [e for e in match.events if e[1] == "vote_close"]
    assert closes and closes[0][2] == "unanimous"
    assert set(match.votes.values()) == {"Yes"}


def test_vote_opens_at_most_once_per_match():
    for seed in range(10):
        for random_votes in (True, False):
            match = run_match(make_config(), seed, random_votes=random_votes)
            opens = [e for e in match.events if e[1] == "vote_open"]
            assert len(opens) <= 1, f"vote reopened for seed {seed}"


def test_vote_opens_only_when_exactly_three_alive():
    cfg = make_config(player_count=4)
    for seed in range(10):
        match = run_match(cfg, seed)
        opens = [e for e in match.events if e[1] == "vote_open"]
        for open_event in opens:
            # deaths at the same timestamp are processed earlier in the same tick
            exits = sum(
                1 for e in match.events if e[1] == "died" and e[0] <= open_event[0]
            )
            assert cfg["playerCount"] - exits == 3


def test_same_seed_replays_identical_vote_evidence():
    first = run_match(make_config(), 4)
    second = run_match(make_config(), 4)
    vote_events = lambda m: [e for e in m.events if e[1].startswith("vote")]
    assert first.outcome == second.outcome
    assert vote_events(first) == vote_events(second)
    assert first.votes == second.votes


def main():
    tests = [
        test_bot_votes_are_single_yes_or_no_from_abstain,
        test_disabled_bot_votes_leave_all_abstain_and_never_surrender,
        test_collective_surrender_requires_unanimous_yes_close,
        test_vote_opens_at_most_once_per_match,
        test_vote_opens_only_when_exactly_three_alive,
        test_same_seed_replays_identical_vote_evidence,
    ]
    for test in tests:
        test()
        print(f"PASS {test.__name__}")
    print(
        f"{len(tests)} bot-voting assumption tests passed; policy approval and "
        "C# parity are separate concerns."
    )


if __name__ == "__main__":
    main()
