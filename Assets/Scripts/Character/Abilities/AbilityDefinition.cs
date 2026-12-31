using UnityEngine;

namespace ProjectSplit.Character
{
    // Base of every ability asset. A personality lists the abilities it gives to the character.
    // Each ability is plain configuration: its behavior lives in a controller used by the motor.
    public abstract class AbilityDefinition : ScriptableObject
    {
    }
}
