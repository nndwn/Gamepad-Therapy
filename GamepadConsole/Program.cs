
using System.Runtime.InteropServices;


namespace GamepadConsole;

enum Units
{
    Second, Minute
}

enum Levels
{
    Low, Medium, High
}

enum Pattern
{
    Constant , Pulse , Wave , Heartbeat
}


class Program
{
    [DllImport("xinput1_4.dll")]
    private static extern int XInputSetState(int dwUserIndex, ref XINPUT_VIBRATION pVibration);

    [DllImport("xinput1_4.dll")]
    private static extern int XInputGetState(int dwUserIndex, out XINPUT_STATE pState);
    
    [StructLayout(LayoutKind.Explicit)]
    private struct XINPUT_STATE
    {
        [FieldOffset(0)]
        public uint dwPacketNumber;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct XINPUT_VIBRATION
    {
        public ushort wLeftMotorSpeed;
        public ushort wRightMotorSpeed;
    }



    private static void ExecuteVibration(List<int> controllers ,int duration, Units unit, Levels level, Pattern pattern)
    {
        var durationMs = unit switch
        {
            Units.Second => duration * 1000,
            Units.Minute => duration * 60 * 1000,
            _ => duration * 1000
        };

        var maxIntensity = level switch
        {
            Levels.Low => 20000,
            Levels.Medium => 40000,
            Levels.High => 65535,
            _ => 40000
        };
        
        Console.WriteLine($"--- Sesi Terapi Dimulai ---");
        Console.WriteLine($"Mode    : {pattern}");
        Console.WriteLine($"Level   : {level}");
        Console.WriteLine($"Duration  : {duration} {unit}");
        Console.WriteLine($"Device  : {controllers.Count} Gamepad Active");
        Console.WriteLine("Press [ESC] for Stop");
        var startTime = DateTime.Now;
        var isStoppedManually = false;

        while ((DateTime.Now - startTime).TotalMilliseconds < durationMs)
        {

            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true).Key;
                if (key == ConsoleKey.Escape)
                {
                    isStoppedManually = true;
                    break;
                }
            }

            var elapsed = (DateTime.Now - startTime).TotalMilliseconds;
            var currentIntensity = CalculateIntensity(pattern, elapsed, maxIntensity);
            if (elapsed < 3000)
            {
                currentIntensity = (int)(currentIntensity * (elapsed / 3000.0));
            }


            var vib = new XINPUT_VIBRATION { wLeftMotorSpeed = (ushort)currentIntensity, wRightMotorSpeed = (ushort)currentIntensity };
            foreach (var id in controllers) 
            {
                XInputSetState(id, ref vib);
            }

            Thread.Sleep(50);
        }
        
        var stopVib = new XINPUT_VIBRATION { wLeftMotorSpeed = 0, wRightMotorSpeed = 0 };
        foreach (var id in controllers) XInputSetState(id, ref stopVib);
        
        Console.WriteLine( isStoppedManually ? "\n!!! BERHENTI DARURAT: Sesi dihentikan oleh pengguna !!!" : "\n--- Sesi Terapi Selesai ---");
    }
    
    private static int CalculateIntensity(Pattern pattern, double elapsed, int max)
    {
        return pattern switch
        {
            Pattern.Pulse => (elapsed % 1000 < 500) ? max : 0,
            Pattern.Wave => (int)(max * Math.Abs(Math.Sin(Math.PI * elapsed / 2000))),
            Pattern.Heartbeat => HeartbeatLogic(elapsed, max),
            _ => max
        };
    }

    private static int HeartbeatLogic(double elapsed, int max)
    {
        var mod = elapsed % 1500;
        if (mod < 150 || (mod > 200 && mod < 400)) return max;
        return 0;
    }
    
    public static void Main(string[] args)
    {
        var duration = 1;
        var unit = Units.Second;
        var level = Levels.Medium;
        var pattern = Pattern.Constant;

        var activeControllers = new List<int>();

        for (var i = 0; i < 4; i++)
        {
            if (XInputGetState(i, out _) == 0) activeControllers.Add(i);
        }

        if (activeControllers.Count == 0)
        {
            Console.WriteLine("Warning : Gamepad Not Found");
            return;
        }
        

        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--") || i + 1 >= args.Length) continue;
            
            var key = args[i].ToLower();
            var value = args[i + 1];
            switch (key)
            {
                case "--duration":
                    if (!int.TryParse(value, out duration))
                    {
                        Console.WriteLine("Error: Duration must be an integer");
                        return;
                    }
                    break;
                case "--unit":
                    if (!Enum.TryParse(value, true, out unit))
                    {
                        Console.WriteLine($"Error: Invalid unit '{value}'. Use {Units.Minute} or {Units.Second}");
                        return;
                    }

                    break;
                case "--level":
                    if (!Enum.TryParse(value, true, out level))
                    {
                        Console.WriteLine($"Error: Invalid level '{value}'. Use {Levels.Low}, {Levels.Medium}, or {Levels.High}.");
                        return;
                    }
                    break;
                case "--pattern":
                    if (!Enum.TryParse(value, true, out pattern))
                    {
                        Console.WriteLine($"Error : Pattern '{value}' not found, Use {Pattern.Constant} , {Pattern.Pulse}, {Pattern.Heartbeat} , or {Pattern.Wave}");
                        return;
                    }
                    break;
            }

            i++;
        }

        ExecuteVibration(activeControllers, duration, unit, level, pattern);
    }
}