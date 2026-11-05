namespace InstalingBot.CommandBooleans;

public static class BooleanExtensions
{
    extension(BooleanValue value)
    {
        public bool? ToBool() => value switch
        {
            BooleanValue.True => true,
            BooleanValue.False => false,
            _ => null
        };
    }
}
