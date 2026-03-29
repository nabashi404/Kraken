namespace Kraken.Models;

internal class BotInput(string input)
{
    public Combo Combo { get; } = new Combo(input);

    private readonly string _input = input;

    public override string ToString() => _input;
}
