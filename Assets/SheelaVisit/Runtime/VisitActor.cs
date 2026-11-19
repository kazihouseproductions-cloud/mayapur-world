using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class VisitActor : MonoBehaviour
{
    public Transform puppet;
    public Animator animator;
    public Transform leftFoot, rightFoot, leftArm, rightArm;
    public Transform waveUpper, waveLower;
    public float walkSpeed = 2.25f;

    CharacterController body;
    Vector3 puppetRest;
    float stepClock;
    bool walking, hopping;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        puppetRest = puppet.localPosition;
    }

    public void Place(Vector3 position, Vector3 facing)
    {
        body.enabled = false;
        transform.position = position;
        body.enabled = true;
        StopMoving();
        Face(facing);
    }

    public void Face(Vector3 worldPoint)
    {
        Vector3 direction = worldPoint - transform.position;
        direction.y = 0;
        if (direction.sqrMagnitude > 0.00001f) transform.rotation = Quaternion.LookRotation(direction);
    }

    void Turn(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 640f * Time.deltaTime);
    }

    void Pose(bool walk, bool jump)
    {
        walking = walk;
        hopping = jump;
        if (animator != null && animator.isInitialized)
        {
            animator.SetBool("Moving", walk);
            animator.SetBool("Jumping", jump);
        }
    }

    public void StopMoving()
    {
        Pose(false, false);
        puppet.localPosition = puppetRest;
    }

    public IEnumerator WalkTo(Vector3 destination, VisitSound sound)
    {
        Pose(true, false);
        float stalled = 0f, footTimer = .18f;
        while (true)
        {
            Vector3 delta = destination - transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude < .0025f || stalled > .32f) break;
            Turn(delta.normalized);
            Vector3 oldPosition = transform.position;
            body.Move(Vector3.ClampMagnitude(delta, walkSpeed * Time.deltaTime));
            if (Time.deltaTime > 0f && (transform.position - oldPosition).sqrMagnitude < .00000001f) stalled += Time.deltaTime;
            else stalled = 0f;
            footTimer -= Time.deltaTime;
            if (footTimer <= 0f) { sound.Step(); footTimer = .32f; }
            yield return null;
        }
        StopMoving();
    }

    public IEnumerator HopTo(Vector3 destination, VisitSound sound, int note)
    {
        Vector3 start = transform.position;
        destination.y = start.y;
        Vector3 direction = destination - start;
        if (direction.sqrMagnitude > .003f) Face(destination);
        float duration = Mathf.Clamp(.40f + direction.magnitude * .18f, .46f, .83f);
        float lift = Mathf.Clamp(.30f + direction.magnitude * .11f, .31f, .57f);
        Pose(false, true);
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float u = Mathf.Clamp01(t / duration);
            float travel = u*u*(3f-2f*u);
            Vector3 next = Vector3.Lerp(start, destination, travel);
            body.Move(next - transform.position);
            puppet.localPosition = puppetRest + Vector3.up * (4f*lift*u*(1f-u));
            yield return null;
        }
        body.Move(destination - transform.position);
        StopMoving();
        sound.Land(note);
    }

    public IEnumerator Wave(float duration)
    {
        if (waveUpper == null || waveLower == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }
        bool animatorWasEnabled = animator != null && animator.enabled;
        if (animatorWasEnabled) animator.enabled = false;
        Quaternion upperRest = waveUpper.localRotation;
        Quaternion lowerRest = waveLower.localRotation;
        Vector3 oldDirection = (waveLower.position - waveUpper.position).normalized;
        Vector3 raisedDirection = (transform.right * .78f + Vector3.up * .9f + transform.forward * .15f).normalized;
        Quaternion raisedWorld = Quaternion.FromToRotation(oldDirection, raisedDirection) * waveUpper.rotation;
        Quaternion raisedLocal = Quaternion.Inverse(waveUpper.parent.rotation) * raisedWorld;
        for (float t=0; t<duration; t+=Time.deltaTime)
        {
            float weight = Mathf.SmoothStep(0f,1f,Mathf.Min(t, duration-t) / .21f);
            waveUpper.localRotation = Quaternion.Slerp(upperRest, raisedLocal, weight);
            waveLower.localRotation = lowerRest * Quaternion.Euler(0, 0, Mathf.Sin(t*13f)*23f*weight);
            yield return null;
        }
        waveUpper.localRotation = upperRest;
        waveLower.localRotation = lowerRest;
        if (animatorWasEnabled) animator.enabled = true;
    }

    void LateUpdate()
    {
        if (leftFoot == null) return;
        if (walking) stepClock += Time.deltaTime * 13.5f;
        float step = walking ? Mathf.Sin(stepClock) : 0f;
        leftFoot.localRotation = Quaternion.Euler(hopping ? -22f : step*25f,0,0);
        rightFoot.localRotation = Quaternion.Euler(hopping ? -22f : -step*25f,0,0);
        leftArm.localRotation = Quaternion.Euler(-step*16f,0,hopping ? -28f : 0f);
        rightArm.localRotation = Quaternion.Euler(step*16f,0,hopping ? 28f : 0f);
        if (!hopping) puppet.localPosition = puppetRest + Vector3.up * (walking ? Mathf.Abs(step)*.035f : .007f*Mathf.Sin(Time.time*2.6f));
    }
}
