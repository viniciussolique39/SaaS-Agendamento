using Android.App;
using Android.Runtime;

namespace AgendamentoLocal.Mobile;

[Application(NetworkSecurityConfig = "@xml/network_security_config")]
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
