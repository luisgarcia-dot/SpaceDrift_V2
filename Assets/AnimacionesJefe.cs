using UnityEngine;

public class AnimacionesJefe : MonoBehaviour
{
    Animator animator;
    string triggerName = "AtaqueMano";
    float timeholder;

    [SerializeField] float timer = 1f;

    void Start()
    {
        animator = GetComponent<Animator>();
        timeholder = timer;
    }


    // Update is called once per frame
    void Update()
    {
        if (animator == null) return;
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            animator.SetTrigger(triggerName);
            timer = timeholder;
        }
    }
}
