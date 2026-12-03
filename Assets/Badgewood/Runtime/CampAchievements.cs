using UnityEngine;

namespace Badgewood
{
    public static class CampAchievements
    {
        public sealed class Entry
        {
            public readonly string id, title, description;
            public Entry(string id, string title, string description) { this.id = id; this.title = title; this.description = description; }
        }
        public static readonly Entry[] All = {
            new Entry("birds", "Birdwatcher", "Observe five different birds and earn the Bird Watching Badge."),
            new Entry("campfire", "Firekeeper", "Gather the supplies and build the campfire."),
            new Entry("diving", "Cliff Diver", "Complete all three cliff-diving stages."),
            new Entry("scavenger", "Treasure Scout", "Find every item in the scavenger hunt."),
            new Entry("flawless", "First Flight", "Complete each of the three diving stages on its very first attempt in one stay."),
            new Entry("secret", "A Little Secret", "Find the hidden golden keepsake somewhere in camp."),
            new Entry("all_badges", "Happy Camper", "Earn all four activity badges during one stay.")
        };
        public static bool Earned(int index) => PlayerPrefs.GetInt("badgewood.achievement." + All[index].id, 0) == 1;
        public static bool Unlock(int index)
        {
            if (Earned(index)) return false;
            PlayerPrefs.SetInt("badgewood.achievement." + All[index].id, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
