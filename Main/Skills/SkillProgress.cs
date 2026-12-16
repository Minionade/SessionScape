namespace SessionScape.Main.Skills
{
    public class SkillProgress
    {
        public double Experience { get; set; }
        public int Level => SkillExperience.GetLevel(Experience);
    }

    public static class SkillExperience
    {
        public const int MaximumLevel = 99;

        public static int GetExperienceForLevel(int level)
        {
            if (level <= 1) return 0;
            level = System.Math.Min(level, MaximumLevel);
            int points = 0;
            for (int current = 1; current < level; current++)
                points += (int)System.Math.Floor(current + 300d * System.Math.Pow(2d, current / 7d));
            return (int)System.Math.Floor(points / 4d);
        }

        public static int GetLevel(double experience)
        {
            int level = 1;
            for (int candidate = 2; candidate <= MaximumLevel; candidate++)
            {
                if (experience < GetExperienceForLevel(candidate)) break;
                level = candidate;
            }
            return level;
        }

        public static int GetExperienceToNextLevel(double experience)
        {
            int level = GetLevel(experience);
            return level == MaximumLevel ? 0 : System.Math.Max(0, GetExperienceForLevel(level + 1) - (int)experience);
        }
    }
}