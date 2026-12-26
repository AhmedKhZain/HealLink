namespace Common.DataConvrters;

[AttributeUsage(AttributeTargets.Enum)]
public sealed class StoreAsStringAttribute : Attribute
{
    public int MaxLength { get; }
    public StoreAsStringAttribute(int maxLength = 50)
    {
        MaxLength = maxLength;
    }
}
