using UnityEngine;

public class SlowMotionTrigger : MonoBehaviour
{
    public float slowScale = 0.2f;
    public float duration = 1.5f;

    private bool triggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        if (other.GetComponent<PlayerController>())
        {
            triggered = true;
            StartCoroutine(SlowMotion());
        }
    }

    System.Collections.IEnumerator SlowMotion()
    {
        Time.timeScale = slowScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        yield return new WaitForSecondsRealtime(duration);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }
}