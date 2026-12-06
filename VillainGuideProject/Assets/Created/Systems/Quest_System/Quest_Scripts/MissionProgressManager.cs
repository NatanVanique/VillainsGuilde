using UnityEngine;

public sealed class MissionProgressManager : MonoBehaviour
{
    [SerializeField] private Transform missionList;
    [SerializeField] private MissionProgressEntry missionPrefab;

    internal MissionProgressEntry TrackMission(CreateQuest_Data quest, float deadline)
    {
        if (missionPrefab == null || missionList == null)
        {
            return null;
        }

        MissionProgressEntry entry = Instantiate(missionPrefab, missionList, false);
        entry.transform.SetAsLastSibling();
        entry.Initialize(quest, deadline);
        return entry;
    }
}
