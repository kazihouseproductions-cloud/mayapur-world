using UnityEngine;

public sealed class ChalkSquare : MonoBehaviour
{
    public int number;
    public Transform halo;
    public GameObject guide;
    bool lit;
    float flashUntil;

    public void Illuminate(bool value)
    {
        lit = value;
        guide.SetActive(value);
        halo.gameObject.SetActive(value || Time.time < flashUntil);
    }

    public void Flash()
    {
        flashUntil = Time.time + .35f;
        halo.gameObject.SetActive(true);
    }

    void Update()
    {
        if (lit || Time.time < flashUntil)
        {
            float pulse = 1f + .045f * Mathf.Sin(Time.time * 6f);
            halo.localScale = new Vector3(pulse,1,pulse);
            if (lit) guide.transform.localPosition = new Vector3(0,.17f+.035f*Mathf.Sin(Time.time*6),.24f);
        }
        else if (halo.gameObject.activeSelf) halo.gameObject.SetActive(false);
    }
}
