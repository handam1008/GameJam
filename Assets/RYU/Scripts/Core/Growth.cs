namespace TinyWorld
{
    public class Growth
    {
        public readonly int Max;
        public int Level { get; private set; }
        public int Exp { get; private set; }
        public int Need => 20 + Level * 10;
        public bool Full => Level >= Max;
        public float Ratio => Full ? 1f : Exp / (float)Need;

        public Growth(int level = 1, int max = 99, int exp = 0)
        {
            Level = level;
            Max = max;
            Exp = exp;
        }

        public int Gain(int amount)
        {
            int before = Level;
            Exp += amount;
            while (!Full && Exp >= Need)
            {
                Exp -= Need;
                Level++;
            }
            if (Full) Exp = 0;
            return Level - before;
        }
    }
}
