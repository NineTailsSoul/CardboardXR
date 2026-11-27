namespace CardboardXR.Demos.SoloLeveling
{
    // The numbers in the status window. No Unity code here, so it is easy to test.
    public readonly struct SystemStatus
    {
        public readonly int Level;
        public readonly int MaxHp;
        public readonly int MaxMp;
        public readonly int Strength;
        public readonly int Agility;
        public readonly int Sense;

        public SystemStatus(int level, int maxHp, int maxMp, int strength, int agility, int sense)
        {
            Level = level;
            MaxHp = maxHp;
            MaxMp = maxMp;
            Strength = strength;
            Agility = agility;
            Sense = sense;
        }
    }

    public static class SoloLevelingRules
    {
        public const int k_MaxLevel = 99;

        public static SystemStatus Start() => new SystemStatus(1, 100, 50, 10, 10, 10);

        // One level up: more of everything. At the max level, nothing changes.
        public static SystemStatus LevelUp(SystemStatus status)
        {
            if (status.Level >= k_MaxLevel)
                return status;
            return new SystemStatus(status.Level + 1, status.MaxHp + 20, status.MaxMp + 10,
                                    status.Strength + 3, status.Agility + 3, status.Sense + 3);
        }
    }
}
