using System.Collections;
using FMODUnity;
using UnityEngine;
using UnityEngine.UI;

public sealed class OptionsAudio : MonoBehaviour
{
    private const string TestEvent = "event:/SFX/Duck_Sound";
    private static readonly string[] BusPaths = { "bus:/Master", "bus:/Master/Music", "bus:/Master/SFX" };
    private static readonly string[] VolumeKeys = { "Options.Master", "Options.Music", "Options.Sfx" };

    [SerializeField] private Slider masterVolume;
    [SerializeField] private Slider musicVolume;
    [SerializeField] private Slider sfxVolume;
    [SerializeField] private Button testButton;

    private readonly FMOD.Studio.Bus[] buses = new FMOD.Studio.Bus[3];
    private readonly float[] volumes = new float[3];
    private bool volumesChanged;

    internal Button TestButton => testButton;

    internal void Initialize(MonoBehaviour coroutineHost)
    {
        for (int i = 0; i < volumes.Length; i++)
            volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKeys[i], 0.5f));

        RefreshSliders();
        testButton.interactable = false;
        coroutineHost.StartCoroutine(WaitForBuses());
    }

    internal void RefreshSliders()
    {
        masterVolume.SetValueWithoutNotify(volumes[0]);
        musicVolume.SetValueWithoutNotify(volumes[1]);
        sfxVolume.SetValueWithoutNotify(volumes[2]);
    }

    internal void SaveVolumes()
    {
        if (!volumesChanged)
            return;

        PlayerPrefs.Save();
        volumesChanged = false;
    }

    public void SetMasterVolume(float value) => SetVolume(0, value);
    public void SetMusicVolume(float value) => SetVolume(1, value);
    public void SetSfxVolume(float value) => SetVolume(2, value);

    public void TestSound() => RuntimeManager.PlayOneShot(TestEvent);

    private void SetVolume(int channel, float value)
    {
        volumes[channel] = value;
        if (buses[channel].isValid())
            buses[channel].setVolume(value);
        PlayerPrefs.SetFloat(VolumeKeys[channel], value);
        volumesChanged = true;
    }

    private IEnumerator WaitForBuses()
    {
        var retry = new WaitForSecondsRealtime(0.25f);
        while (true)
        {
            if (RuntimeManager.IsInitialized)
            {
                var studio = RuntimeManager.StudioSystem;
                testButton.interactable = studio.getEvent(TestEvent, out _) == FMOD.RESULT.OK;
                bool allBusesReady = true;
                for (int i = 0; i < buses.Length; i++)
                {
                    if (buses[i].isValid())
                        continue;

                    if (studio.getBus(BusPaths[i], out buses[i]) == FMOD.RESULT.OK)
                        buses[i].setVolume(volumes[i]);
                    else
                        allBusesReady = false;
                }

                if (testButton.interactable && allBusesReady)
                    yield break;
            }

            yield return retry;
        }
    }

    private void OnDisable() => SaveVolumes();
    private void OnApplicationQuit() => SaveVolumes();
}
