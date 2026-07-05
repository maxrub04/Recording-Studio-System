using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class MixingConsole : Equipment
{
    public int ChannelCount { get; private set; }
    public int SampleRate { get; private set; }
    
    private MixingConsole() { }

    private MixingConsole(
        int channelCount,
        int sampleRate,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate) : base(name, serialNumber, status, price, purchaseDate)
    {
        if (channelCount <= 0)
            throw new ArgumentException("Channel count must be greater than zero.");
        if (sampleRate <= 0)
            throw new ArgumentException("Sample rate must be greater than zero.");

        ChannelCount = channelCount;
        SampleRate = sampleRate;
    }

    public static MixingConsole Create(
        int channelCount,
        int sampleRate,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate)
        => new MixingConsole(channelCount, sampleRate, name, serialNumber, status, price, purchaseDate);
}
