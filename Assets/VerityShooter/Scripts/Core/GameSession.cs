using System;
using UnityEngine;

namespace VerityShooter.Core
{
    /// <summary>
    /// One run of Verity Shooter. The original game awarded score for every kill, converted
    /// score into "veritymani" (100 score = 1 veritymani) and kept a persistent best score.
    /// </summary>
    public class GameSession
    {
        public const int ScorePerVeritymani = 100;
        public const int KillsToBoss = 15;

        public readonly SaveData Save;

        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int MiniKills { get; private set; }
        public float RunTime { get; private set; }
        public bool BossStarted { get; private set; }
        public bool BossDefeated { get; private set; }
        public bool SecretFound { get; private set; }
        public bool Finished { get; private set; }
        public int RunVeritymani { get; private set; }

        public int KillsRemainingForBoss => Mathf.Max(0, KillsToBoss - Kills);
        public bool BossUnlocked => Kills >= KillsToBoss;
        public int DisplayedCurrency => Save.veritymani + RunVeritymani;

        public event Action Changed;
        public event Action BossUnlockedEvent;
        public event Action BossStartedEvent;
        public event Action BossDefeatedEvent;
        public event Action FinishedEvent;

        public GameSession(SaveData save)
        {
            Save = save ?? new SaveData();
            ResetRun();
        }

        public void ResetRun()
        {
            Score = 0;
            Kills = 0;
            MiniKills = 0;
            RunTime = 0f;
            BossStarted = false;
            BossDefeated = false;
            SecretFound = false;
            Finished = false;
            RunVeritymani = 0;
            RaiseChanged();
        }

        public void Tick(float dt)
        {
            if (Finished) return;
            RunTime += Mathf.Max(0f, dt);
        }

        public void AddScore(int amount)
        {
            if (Finished || amount == 0) return;
            Score = Mathf.Max(0, Score + amount);
            RunVeritymani = Score / ScorePerVeritymani;
            RaiseChanged();
        }

        public void RegisterKill(int score, bool mini)
        {
            if (Finished) return;
            if (mini)
            {
                MiniKills++;
            }
            else
            {
                Kills++;
            }
            AddScore(score);
            if (!mini && Kills == KillsToBoss)
            {
                BossUnlockedEvent?.Invoke();
            }
            RaiseChanged();
        }

        /// <summary>
        /// Spends veritymani earned during the current run. The run score is reduced so
        /// the conversion at the end of the run stays consistent with the original 100:1 ratio.
        /// </summary>
        public bool SpendRunCurrency(int amount)
        {
            if (amount <= 0) return true;
            if (Finished || RunVeritymani < amount) return false;
            Score = Mathf.Max(0, Score - amount * ScorePerVeritymani);
            RunVeritymani = Score / ScorePerVeritymani;
            RaiseChanged();
            return true;
        }

        public void AddSavedCurrency(int amount)
        {
            Save.veritymani = Mathf.Max(0, Save.veritymani + amount);
            SaveSystem.SaveProgress(Save);
            RaiseChanged();
        }

        public void StartBoss()
        {
            if (BossStarted) return;
            BossStarted = true;
            BossStartedEvent?.Invoke();
            RaiseChanged();
        }

        public void DefeatBoss()
        {
            if (BossDefeated) return;
            BossDefeated = true;
            Save.bossDefeated = true;
            AddScore(5000);
            BossDefeatedEvent?.Invoke();
            RaiseChanged();
        }

        public void FindSecret()
        {
            if (SecretFound) return;
            SecretFound = true;
            Save.secretFound = true;
            AddScore(500);
            RaiseChanged();
        }

        /// <summary>Converts the run score into currency and writes the result to the save file.</summary>
        public void FinishRun(bool victory)
        {
            if (Finished) return;
            Finished = true;
            RunVeritymani = Score / ScorePerVeritymani;
            Save.veritymani += RunVeritymani;
            Save.runs++;
            if (Score > Save.bestScore) Save.bestScore = Score;
            if (victory) Save.bossDefeated = true;
            SaveSystem.SaveProgress(Save);
            FinishedEvent?.Invoke();
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
        }
    }
}
