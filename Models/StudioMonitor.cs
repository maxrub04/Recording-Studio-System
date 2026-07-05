using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class StudioMonitor : Equipment
{
    public int Wattage { get; private set; }
    public string FrequencyResponse { get; private set; } = null!;
    
    private StudioMonitor() { }

    private StudioMonitor(
        int wattage,
        string frequencyResponse,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate) : base(name, serialNumber, status, price, purchaseDate)
    {
        if (wattage <= 0)
            throw new ArgumentException("Wattage must be greater than zero.");
        if (string.IsNullOrWhiteSpace(frequencyResponse))
            throw new ArgumentException("Frequency response cannot be empty.");

        Wattage = wattage;
        FrequencyResponse = frequencyResponse.Trim();
    }

    public static StudioMonitor Create(
        int wattage,
        string frequencyResponse,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate)
        => new StudioMonitor(wattage, frequencyResponse, name, serialNumber, status, price, purchaseDate);
}
