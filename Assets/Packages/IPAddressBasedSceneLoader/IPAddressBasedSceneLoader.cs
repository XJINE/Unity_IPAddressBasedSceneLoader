using System;
using System.Collections;
using System.Linq;
using System.Net;
using SceneObjects;
using UnityEngine;
using UnityEngine.SceneManagement;

public class IPAddressBasedSceneLoader : SingletonMonoBehaviour<IPAddressBasedSceneLoader>
{
    [Serializable]
    public class Setting
    {
        public string      ipAddress;
        public SceneObject scene;

        public bool TryGetAddress(out IPAddress address)
        {
            return IPAddress.TryParse(ipAddress?.Trim(), out address);
        }
    }

    private const float AddressCheckIntervalSec = 1f;

    [field: SerializeField] public float               AddressWaitTimeSec  { get; private set; } = 30f;
    [field: SerializeField] public float               LoadDelayTimeSec    { get; private set; } = 10f;
    [field: SerializeField] public KeyCode             LoadImmediatelyKey  { get; private set; } = KeyCode.Return;
    [field: SerializeField] public bool                RunInBackground     { get; private set; } = true;
    [field: SerializeField] public LoadSceneParameters LoadSceneParameters { get; private set; }
    [field: SerializeField] public Setting[]           Settings            { get; private set; }
                            public Setting             LoadSetting         { get; private set; }
                            public bool                IsLoaded            { get; private set; }
                            public string              ErrorMessage        { get; private set; }
                            public IPAddress[]         LocalAddresses      { get; private set; } = Array.Empty<IPAddress>();
                            public bool                HasError => ErrorMessage != null;
                            public float               RemainingTimeSec            => _loadTimeSec        - Time.timeSinceLevelLoad;
                            public float               AddressWaitRemainingTimeSec => _addressWaitTimeSec - Time.timeSinceLevelLoad;

    private float _loadTimeSec;
    private float _addressWaitTimeSec;

    private void Start()
    {
        if (RunInBackground)
        {
            Application.runInBackground = true;
        }

        StartCoroutine(WaitAddressAndLoadScene());
    }

    private void Update()
    {
        if (LoadSetting == null || IsLoaded || HasError || LoadImmediatelyKey == KeyCode.None)
        {
            return;
        }

        if (Input.GetKeyDown(LoadImmediatelyKey))
        {
            StopAllCoroutines();
            LoadScene();
        }
    }

    private IEnumerator WaitAddressAndLoadScene()
    {
        // NOTE:
        // The address may not be assigned yet just after the OS boots.
        // So this retries until AddressWaitTimeSec passes.
        // The loopback setting (ex. 127.0.0.1) matches any machine,
        // so it is used only when no other setting matched in time.

        _addressWaitTimeSec = Time.timeSinceLevelLoad + AddressWaitTimeSec;

        while (true)
        {
            LoadSetting = FindLoadSetting(out var error);

            if (LoadSetting != null)
            {
                break;
            }

            if (AddressWaitRemainingTimeSec <= 0f)
            {
                LoadSetting = FindLoopbackSetting();

                if (LoadSetting != null)
                {
                    if (error != null)
                    {
                        Debug.LogWarning(nameof(IPAddressBasedSceneLoader) + " : " + error, this);
                    }

                    break;
                }

                Fail(error ?? "No setting matches the local addresses.");
                yield break;
            }

            yield return new WaitForSeconds(AddressCheckIntervalSec);
        }

        _loadTimeSec = Time.timeSinceLevelLoad + LoadDelayTimeSec;

        yield return new WaitForSeconds(LoadDelayTimeSec);

        LoadScene();
    }

    private Setting FindLoadSetting(out string error)
    {
        error = null;

        try
        {
            LocalAddresses = IPAddressUtil.GetLocalAddresses();
        }
        catch (System.Exception exception)
        {
            error = "Failed to get the local addresses. : " + exception.Message;
            return null;
        }

        return Settings.FirstOrDefault(setting => setting.TryGetAddress(out var address)
                                               && LocalAddresses.Any(localAddress => IsSameAddress(localAddress, address)));
    }

    private Setting FindLoopbackSetting()
    {
        return Settings.FirstOrDefault(setting => setting.TryGetAddress(out var address)
                                               && IPAddress.IsLoopback(address));
    }

    private static bool IsSameAddress(IPAddress a, IPAddress b)
    {
        // NOTE:
        // Compare by bytes to ignore the IPv6 scope id.

        return a.AddressFamily == b.AddressFamily
            && a.GetAddressBytes().SequenceEqual(b.GetAddressBytes());
    }

    private void LoadScene()
    {
        var path = LoadSetting.scene?.Path;

        if (string.IsNullOrEmpty(path))
        {
            Fail("The scene is not set.");
            return;
        }

        if (SceneUtility.GetBuildIndexByScenePath(path) < 0)
        {
            Fail("The scene is not in the Build Settings. : " + path);
            return;
        }

        try
        {
            SceneManager.LoadScene(path, LoadSceneParameters);
        }
        catch (System.Exception exception)
        {
            Fail("Failed to load the scene. : " + exception.Message);
            return;
        }

        IsLoaded = true;
    }

    private void Fail(string message)
    {
        ErrorMessage = message;

        Debug.LogError(nameof(IPAddressBasedSceneLoader) + " : " + message, this);
    }
}