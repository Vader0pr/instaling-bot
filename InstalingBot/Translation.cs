namespace InstalingBot;

public sealed class Translation(string word, string example, string translated)
{
    public string Word { get; set; } = word;
    public string Example { get; set; } = example;
    public string Translated { get; set; } = translated;
}
