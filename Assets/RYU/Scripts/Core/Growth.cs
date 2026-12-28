namespace TinyWorld
{
    public class Growth
    {
        public int Level { get; private set; } = 1;
        public int Exp { get; private set; }
        public int Need => 20 + Level * 10;

        public int Gain(int amount)
        {
            int before = Level;
            Exp += amount;
            while (Exp >= Need)
            {
                Exp -= Need;
                Level++;
            }
            return Level - before;
        }
    }
}
