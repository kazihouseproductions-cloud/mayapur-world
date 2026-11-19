using UnityEngine;

public sealed class VisitSound : MonoBehaviour
{
    public AudioSource effects;
    public AudioClip knock, step, hop, greeting, finish, stone;
    static readonly int[] Notes = {0,0,2,4,7,9,12};

    public void Knock() => Play(knock,.88f,1f);
    public void Step() => Play(step,.22f,Random.Range(.91f,1.09f));
    public void Hello() => Play(greeting,.51f,1f);
    public void Pebble() => Play(stone,.48f,1f);
    public void Celebrate() => Play(finish,.64f,1f);

    public void Land(int number)
    {
        float pitch = Mathf.Pow(2f, Notes[Mathf.Clamp(number,0,6)]/12f);
        Play(hop,.55f,pitch);
    }

    void Play(AudioClip clip,float volume,float pitch)
    {
        if (clip == null || effects == null) return;
        effects.pitch = pitch;
        effects.PlayOneShot(clip,volume);
    }
}
