namespace Autopilot
{
    public readonly struct StageConfig
    {
        public readonly int Length;
        public readonly float Speed;
        public readonly float WaveGap;
        public readonly float DoubleChance;
        public readonly float MergeChance;

        StageConfig(int length, float speed, float waveGap, float doubleChance, float mergeChance)
        {
            Length = length;
            Speed = speed;
            WaveGap = waveGap;
            DoubleChance = doubleChance;
            MergeChance = mergeChance;
        }

        public static readonly StageConfig[] All =
        {
            // 距离、车速、波次间距、双车概率、变道概率
            new StageConfig( 95,  9.0f, 26f, 0.00f, 0.00f),
            new StageConfig(112, 10.6f, 24f, 0.12f, 0.00f),
            new StageConfig(130, 12.3f, 23f, 0.21f, 0.10f),
            new StageConfig(145, 14.0f, 22f, 0.30f, 0.20f),
            new StageConfig(160, 15.8f, 21f, 0.39f, 0.30f),
            new StageConfig(176, 17.6f, 20f, 0.48f, 0.40f),
            new StageConfig(194, 19.4f, 19f, 0.57f, 0.50f),
            new StageConfig(210, 21.2f, 18f, 0.66f, 0.60f),
            new StageConfig(226, 23.0f, 17f, 0.75f, 0.70f),
            new StageConfig(250, 25.0f, 16f, 0.84f, 0.80f)
        };
    }
}
