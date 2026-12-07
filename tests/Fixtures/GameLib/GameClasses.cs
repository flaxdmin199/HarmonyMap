// Fake "Assembly-CSharp" game code used by the fixture mods.

namespace Game;

public sealed class Player
{
    public int Health { get; private set; } = 100;

    public void TakeDamage(int amount) => Health -= amount;

    public void TakeDamage(int amount, string source) => Health -= amount;

    public void Heal(int amount) => Health += amount;
}

public sealed class World
{
    public void Tick() { }

    public void Save(string path) { }
}
