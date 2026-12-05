namespace Any2XInput;

internal sealed record RawTelemetry(float[] Axes,bool[] Buttons,byte[] Hats,float[] Accel,float[] Gyro);
internal sealed record InputTelemetryPacket(string Type,string Key,long Sequence,long SentAt,string Name,string Status,string OutputName,bool Live,PadState Input,PadState Output,RawTelemetry? Raw);
internal static class InputTelemetry
{
    public static InputTelemetryPacket Capture(InputSource? d,DeviceConfig? config,long sequence,bool raw)
    {
        bool live=d?.Frame.Live??false;var f=d?.Frame;
        return new("input",d?.Key??"",sequence,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),config?.Nickname??d?.Name??"",d?.Status??"Sin mando",d?.OutputName??"—",live,
            live?f!.Standard:new(),live?d!.Output:new(),raw&&f!=null?new(f.Axes,f.Buttons,f.Hats,[f.Accel.X,f.Accel.Y,f.Accel.Z],[f.Gyro.X,f.Gyro.Y,f.Gyro.Z]):null);
    }
}
