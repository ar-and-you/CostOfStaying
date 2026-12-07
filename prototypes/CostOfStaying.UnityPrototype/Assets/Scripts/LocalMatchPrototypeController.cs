using System;
using System.Collections.Generic;
using CostOfStaying.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace CostOfStaying.UnityPrototype
{
    /// <summary>Offline local-only prototype. Never use as a network authority.</summary>
    public sealed class LocalMatchPrototypeController : MonoBehaviour
    {
        [SerializeField] private Text statusText;
        [SerializeField] private Text gameOverText;
        [SerializeField] private GameObject gameOverPanel;

        private Match _match;
        private ManualClock _clock;
        private List<Guid> _playerIds;
        private int _transferCounter;

        private void Start() => InitializeLocalMatch();

        public void InitializeLocalMatch()
        {
            _clock = new ManualClock();
            var config = new MatchConfig();
            _match = new Match(Guid.Parse("10000000-0000-0000-0000-000000000001"), config, _clock);
            _playerIds = new List<Guid>(config.PlayerCount);
            _transferCounter = 0;
            for (int i = 0; i < config.PlayerCount; i++)
            {
                Guid id = Guid.Parse($"20000000-0000-0000-0000-{i + 1:000000000000}");
                _playerIds.Add(id);
                _match.AddPlayer(id);
            }
            _match.Start();
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            RefreshUi();
        }

        private void Update()
        {
            if (_match == null || _match.State == MatchState.Completed) return;
            double dt = Time.deltaTime;
            if (dt <= 0) return;
            _clock.Advance(dt);
            _match.Tick(dt);
            RefreshUi();
        }

        public void OnTransferButtonPressed()
        {
            if (_match == null || _playerIds == null || _playerIds.Count < 2) return;
            _transferCounter++;
            _match.TryTransfer(_playerIds[0], _playerIds[1], 1.0, $"local-rip-{_transferCounter}");
            RefreshUi();
        }

        public void OnVoteYesButtonPressed()
        {
            if (_match == null || _playerIds == null) return;
            foreach (Guid id in _playerIds) _match.CastVote(id, VoteChoice.Yes);
            RefreshUi();
        }

        private void RefreshUi()
        {
            if (_match == null || _playerIds == null || _playerIds.Count == 0) return;
            if (statusText != null)
            {
                Player first = _match.Players[_playerIds[0]];
                string secondLine = _playerIds.Count > 1
                    ? $"P1 Vitality: {_match.Players[_playerIds[1]].Vitality:F1} | Betrayal: {_match.Players[_playerIds[1]].BetrayalPoints}"
                    : "P1: not configured";
                statusText.text =
                    $"State: {_match.State} | Alive: {_match.AliveCount()}\n" +
                    $"P0 Vitality: {first.Vitality:F1} | Betrayal: {first.BetrayalPoints} ({first.State})\n" +
                    secondLine;
            }
            if (_match.State == MatchState.Completed)
            {
                if (gameOverPanel != null) gameOverPanel.SetActive(true);
                if (gameOverText != null) gameOverText.text = $"Game Over — Outcome: {_match.Outcome}";
            }
        }
    }
}
