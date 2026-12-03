using System;
using System.Collections.Generic;

namespace Badgewood
{
    public enum CampBadge { Birds, Campfire, Diving, Scavenger }

    /// <summary>Run progress only. Lifetime achievements are saved separately.</summary>
    public sealed class CampRunState
    {
        private readonly bool[] badges = new bool[4];
        private readonly int[] diveAttempts = new int[3];
        private readonly bool[] cleared = new bool[3];
        private readonly bool[] firstTry = new bool[3];
        private readonly HashSet<string> scavengerItems = new HashSet<string>(StringComparer.Ordinal);
        public int ScavengerGoal { get; private set; } = 4;
        public int ScavengerCount => scavengerItems.Count;
        public double ElapsedSeconds { get; private set; }
        public bool Completed => BadgeCount == 4;
        public int BadgeCount { get { int count = 0; foreach (bool badge in badges) if (badge) count++; return count; } }
        public bool Flawless => firstTry[0] && firstTry[1] && firstTry[2];
        public bool HasBadge(CampBadge badge) => badges[(int)badge];
        public bool AwardBadge(CampBadge badge)
        {
            if (HasBadge(badge)) return false;
            badges[(int)badge] = true;
            return true;
        }
        public void Tick(double seconds, bool playing)
        {
            if (playing && !Completed && seconds > 0 && !double.IsNaN(seconds) && !double.IsInfinity(seconds)) ElapsedSeconds += seconds;
        }
        public void DiveLaunched(int stage)
        {
            if (stage < 0 || stage >= diveAttempts.Length) throw new ArgumentOutOfRangeException(nameof(stage));
            diveAttempts[stage]++;
        }
        public void DiveCleared(int stage)
        {
            if (stage < 0 || stage >= cleared.Length) throw new ArgumentOutOfRangeException(nameof(stage));
            if (cleared[stage]) return;
            cleared[stage] = true;
            firstTry[stage] = diveAttempts[stage] == 1;
        }
        public bool FoundScavengerItem(string id)
        {
            if (string.IsNullOrEmpty(id) || ScavengerCount >= ScavengerGoal) return false;
            return scavengerItems.Add(id);
        }
        public bool HasScavengerItem(string id) => scavengerItems.Contains(id);
        public void SetScavengerGoal(int count) { if (count > 0) ScavengerGoal = count; }
        public string CompletionTime => TimeSpan.FromSeconds(ElapsedSeconds).ToString(@"hh\:mm\:ss");
    }
}
