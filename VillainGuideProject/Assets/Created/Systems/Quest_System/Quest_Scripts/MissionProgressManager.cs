using UnityEngine;

public sealed class MissionProgressManager : MonoBehaviour
{
    [SerializeField] private Transform missionList;
    [SerializeField] private MissionProgressEntry missionPrefab;

    private void Start()
    {
        EnsureProgressCanvasVisible();
    }

    private void EnsureProgressCanvasVisible()
    {
        if (missionList == null)
            return;

        Canvas canvas = missionList.GetComponentInParent<Canvas>(true);
        if (canvas == null)
            return;

        canvas.gameObject.SetActive(true);
        canvas.enabled = true;
        canvas.overrideSorting = true;
        canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 4);
    }

    internal MissionProgressEntry TrackMission(CreateQuest_Data quest, float deadline)
    {
        EnsureProgressCanvasVisible();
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
