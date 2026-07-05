using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class AudioInterface : Equipment
{
    public int InputCount { get; private set; }
    public int SampleRate { get; private set; }

    // EF Core materialization ctor.
    private AudioInterface() { }

    private AudioInterface(
        int inputCount,
        int sampleRate,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate) : base(name, serialNumber, status, price, purchaseDate)
    {
        if (inputCount <= 0)
            throw new ArgumentException("Input count must be greater than zero.");
        if (sampleRate <= 0)
            throw new ArgumentException("Sample rate must be greater than zero.");

        InputCount = inputCount;
        SampleRate = sampleRate;
    }

    public static AudioInterface Create(
        int inputCount,
        int sampleRate,
        string name,
        string serialNumber,
        EquipmentStatus status,
        decimal price,
        DateTime purchaseDate)
        => new AudioInterface(inputCount, sampleRate, name, serialNumber, status, price, purchaseDate);
}
