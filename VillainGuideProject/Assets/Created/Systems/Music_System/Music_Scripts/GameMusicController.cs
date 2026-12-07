using System;
using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class GameMusicController : MonoBehaviour
{
    [Header(("Music Infos"))]
    [SerializeField] private string musicEvent;
    
    [Header(("Parameters"))] 
    [SerializeField] private string stateParameter;
    private ValuesReferencer.GameStates? lastState;

    public void OnEnable()
    {
        FmodB8.Play(musicEvent).Keep("GameMusic");
        lastState = null;
    }

    private void OnDestroy()
    {
        FmodB8.Stop(musicEvent);
    }
    
    public void Update()
    {
        CheckState();
    }

    private void CheckState()
    {
        var curState = Main_Referencer.Instance.value.curState_GameValues;
        if (curState == lastState) return;

        string stateLabel = curState == ValuesReferencer.GameStates.Tutorial
            ? "Tutorial"
            : curState.ToString();

        FmodB8.GetKept("GameMusic")
            .SetParameterLabel(stateParameter, stateLabel);

        lastState = curState;
    }
}
