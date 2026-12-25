using UnityEditor;
using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Transport;

[InitializeOnLoad]
static class DistrictQABridge
{
    static DistrictQABridge()
    {
        EditorApplication.delayCall += StartLocalConnection;
    }

    static async void StartLocalConnection()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || MCPServiceLocator.TransportManager.IsRunning(TransportMode.Http)) return;
        await MCPServiceLocator.Bridge.StartAsync();
    }
}
