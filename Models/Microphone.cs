using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class Microphone : Equipment
{
    public string PolarPattern { get; private set; } = null!;
    public string FrequencyRange { get; private set; } = null!;
    
    private Microphone() { }

    private Microphone(
        string polarPattern,
        string frequencyRange,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate) : base(name, serialNumber, status, price, purchaseDate)
    {
        if (string.IsNullOrWhiteSpace(polarPattern))
            throw new ArgumentException("Polar pattern cannot be empty.");
        if (string.IsNullOrWhiteSpace(frequencyRange))
            throw new ArgumentException("Frequency range cannot be empty.");

        PolarPattern = polarPattern.Trim();
        FrequencyRange = frequencyRange.Trim();
    }

    public static Microphone Create(
        string polarPattern,
        string frequencyRange,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate)
        => new Microphone(polarPattern, frequencyRange, name, serialNumber, status, price, purchaseDate);
}
