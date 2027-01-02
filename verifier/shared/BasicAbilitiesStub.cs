// Shared compile-only stub for verifiers that compile Planning sources without the Unity Content assembly.
namespace MyriadCreation.Content.Definitions
{
    public class BasicAbilities
    {
        public float strength = 50f;
        public float coordination = 50f;
        public float endurance = 50f;
        public float memory = 50f;
        public float logic = 50f;
        public float inspiration = 50f;
        public float eloquence = 50f;
        public float insight = 50f;
        public float charisma = 50f;
        public float observation = 50f;
        public float intuition = 50f;
        public float reaction = 50f;
        public float Physique => (strength + coordination + endurance) / 3f;
        public float Mind => (memory + logic + inspiration) / 3f;
        public float Diplomacy => (eloquence + insight + charisma) / 3f;
        public float Perception => (observation + intuition + reaction) / 3f;
        public float Overall => (Physique + Mind + Diplomacy + Perception) / 4f;
    }
}
