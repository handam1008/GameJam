namespace TinyWorld
{
    public class PlayerCommands : IInputListener
    {
        readonly ICommandInput input;
        readonly IField field;
        readonly ICompanions companions;
        readonly IPantry pantry;

        public PlayerCommands(ICommandInput input, IField field, ICompanions companions, IPantry pantry)
        {
            this.input = input;
            this.field = field;
            this.companions = companions;
            this.pantry = pantry;
        }

        public void Connect()
        {
            input.CakePressed += Eat;
            input.SkillPressed += UseSkill;
            input.RecallPressed += Recall;
            input.SlotPressed += Summon;
        }

        public void Disconnect()
        {
            input.CakePressed -= Eat;
            input.SkillPressed -= UseSkill;
            input.RecallPressed -= Recall;
            input.SlotPressed -= Summon;
        }

        void Eat()
        {
            if (field.CanControl) pantry.EatCake();
        }

        void UseSkill()
        {
            if (field.CanControl) companions.UseAllySkill();
        }

        void Recall()
        {
            if (field.CanControl) companions.RecallAlly();
        }

        void Summon(int slot)
        {
            if (field.CanControl) companions.SummonSlot(slot);
        }
    }
}
