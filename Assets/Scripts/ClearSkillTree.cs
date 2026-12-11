using UnityEngine;

public class ClearSkillTree : MonoBehaviour
{
    // Wire this to a Button's OnClick in the Inspector when you want a manual reset.
    // Previously this ran on Start() and wiped skill points the moment the component
    // was enabled, which was clobbering the debug starting points.
    public void ClearAll()
    {
        SkillTreeManager skillTreeManager = FindFirstObjectByType<SkillTreeManager>();
        if (skillTreeManager != null)
        {
            skillTreeManager.Reset();
        }
    }
}
