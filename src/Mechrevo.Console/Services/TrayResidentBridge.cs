using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Mechrevo.Console.Services;

/// <summary>
/// v1.1.6 托盘常驻唤醒通道。
/// 关闭按钮改为“隐藏窗口 + 进程常驻”后，主窗口不再可见；而 .NET 的
/// <c>Process.MainWindowHandle</c> 只返回“可见”的主窗口句柄，
/// 因此 TrayOsd 与第二实例都无法再用 RegisterWindowMessage + PostMessage 唤起窗口。
/// 这里提供一个极轻量的命名管道服务端：收到 "show" / "bluetooth" 后回到 UI 线程恢复窗口，
/// 让托盘再次打开时直接复用已加载完成的现有窗口（亚秒级），而不是冷启动一个新进程。
/// </summary>
public static class TrayResidentBridge
{
    private const string PipeNameBase = "MechrevoConsole.Wake.v1";

    private static readonly CancellationTokenSource Cts = new();
    private static int _started;

    /// <summary>与 SandboxRuntime 的单实例互斥名保持一致的沙箱隔离后缀。</summary>
    public static string PipeName => SandboxRuntime.Mode switch
    {
        SandboxMode.PureMock => PipeNameBase + ".SandboxPure",
        SandboxMode.WirelessLive => PipeNameBase + ".SandboxWireless",
        _ => PipeNameBase
    };

    /// <summary>幂等启动监听；<paramref name="onWakeRequest"/> 收到 "show" 或 "bluetooth"。</summary>
    public static void Start(Func<string, Task> onWakeRequest)
    {
        if (Interlocked.Exchange(ref _started, 1) == 1) return;
        _ = Task.Run(() => ListenLoopAsync(onWakeRequest));
    }

    private static async Task ListenLoopAsync(Func<string, Task> onWakeRequest)
    {
        while (!Cts.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(
                    PipeName,
                    PipeDirection.In,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await server.WaitForConnectionAsync(Cts.Token).ConfigureAwait(false);

                using var reader = new StreamReader(server, new UTF8Encoding(false), false, 256, leaveOpen: true);
                string? line = await reader.ReadLineAsync().ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(line))
                    await onWakeRequest(line.Trim()).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // 管道被抢占/宿主退出：短暂退避后重新监听，绝不让异常冒泡到 UI 线程
                try { await Task.Delay(300, Cts.Token).ConfigureAwait(false); }
                catch { break; }
            }
        }
    }
}
