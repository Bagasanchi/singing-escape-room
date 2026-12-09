using UnityEngine;

// Gently rocks and turns a hanging decoration.
public sealed class Sway : MonoBehaviour
{
    public float phase;
    void Update() { transform.localEulerAngles = new Vector3(Mathf.Sin(Time.time*.7f+phase)*4, Time.time*12+phase*40, 0); }
}
