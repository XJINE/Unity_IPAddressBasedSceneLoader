using UnityEngine;

[RequireComponent(typeof(IPAddressBasedSceneLoader))]
public class IPAddressBasedSceneLoaderView : SingletonMonoBehaviour<IPAddressBasedSceneLoaderView>
{
    private void OnGUI()
    {
        var loader = GetComponent<IPAddressBasedSceneLoader>();

        GUILayout.BeginArea(new Rect(10, 10, Screen.width - 10, Screen.height - 10));
        GUILayout.Label(nameof(IPAddressBasedSceneLoader));

        if (loader.LoadSetting != null)
        {
            GUILayout.Label(loader.LoadSetting.ipAddress + " : " + loader.LoadSetting.scene?.Path);
        }

        if (loader.HasError)
        {
            GUILayout.Label("Error : " + loader.ErrorMessage);
        }
        else if (loader.LoadSetting == null)
        {
            var remaining = Mathf.Max(0f, loader.AddressWaitRemainingTimeSec).ToString("F1");
            GUILayout.Label("Waiting for a matching address. (" + remaining + " seconds left)");
        }
        else if (loader.IsLoaded)
        {
            GUILayout.Label("Loaded.");
        }
        else
        {
            var remaining = loader.RemainingTimeSec.ToString("F1");
            GUILayout.Label("This will be loading after " + remaining + " seconds.");
        }

        GUILayout.Label("Settings");

        if(loader.Settings.Length == 0)
        {
            GUILayout.Label(" - No Definitions");
        }

        foreach (var setting in loader.Settings)
        {
            var invalid = setting.TryGetAddress(out _) ? "" : " (Invalid Address)";
            GUILayout.Label(" - " + setting.ipAddress + " : " + setting.scene?.Path + invalid);
        }

        GUILayout.Label("Addresses");

        if(loader.LocalAddresses.Length == 0)
        {
            GUILayout.Label(" - No Definitions");
        }

        foreach (var address in loader.LocalAddresses)
        {
            GUILayout.Label(" - " + address);
        }

        GUILayout.EndArea();
    }
}
