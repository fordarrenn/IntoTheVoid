using UnityEngine;

/// <summary>
/// Procedural skeletal animation controller for the Architect's Rigify metarig.
/// Supports Idle (eerie poised breathing + head tilt), Talking (theatrical speech gestures),
/// and OfferHand (extending right hand out toward Altair during the final choice).
/// </summary>
[DisallowMultipleComponent]
public class ArchitectAnimationController : MonoBehaviour
{
    public enum ArchitectAnimState
    {
        Idle = 0,
        Talking = 1,
        OfferHand = 2
    }

    [Header("State")]
    [SerializeField] private ArchitectAnimState currentState = ArchitectAnimState.Idle;
    [SerializeField] private float blendSpeed = 3.5f;

    [Header("Tuning")]
    [SerializeField] private float breathSpeed = 1.35f;
    [SerializeField] private float idleTiltAmount = 9f;
    [SerializeField] private float gestureIntensity = 1f;
    [SerializeField] private float talkLeanForwardAngle = 12f;
    [Tooltip("Extra downward angle applied to upper arms from T/A-pose bind so arms rest naturally at sides.")]
    [SerializeField] private float armRelaxDownAngle = 32f;

    private Transform _spine;
    private Transform _spine1;
    private Transform _spine2;
    private Transform _spine3;
    private Transform _spine4;
    private Transform _head;

    private Transform _shoulderL;
    private Transform _upperArmL;
    private Transform _forearmL;
    private Transform _handL;

    private Transform _shoulderR;
    private Transform _upperArmR;
    private Transform _forearmR;
    private Transform _handR;

    private Vector3 _bindSpinePos;
    private Quaternion _bindSpineRot;
    private Quaternion _bindSpine1Rot;
    private Quaternion _bindSpine2Rot;
    private Quaternion _bindSpine3Rot;
    private Quaternion _bindSpine4Rot;
    private Quaternion _bindHeadRot;

    private Quaternion _bindShoulderLRot;
    private Quaternion _bindUpperArmLRot;
    private Quaternion _bindForearmLRot;
    private Quaternion _bindHandLRot;

    private Quaternion _bindShoulderRRot;
    private Quaternion _bindUpperArmRRot;
    private Quaternion _bindForearmRRot;
    private Quaternion _bindHandRRot;

    private float _wIdle = 1f;
    private float _wTalk = 0f;
    private float _wOffer = 0f;
    private float _time;
    private bool _initialized;

    public ArchitectAnimState CurrentState => currentState;

    private void Awake()
    {
        CacheBones();
    }

    public void SetState(ArchitectAnimState state)
    {
        currentState = state;
    }

    private void LateUpdate()
    {
        if (!_initialized)
            CacheBones();

        _time += Time.deltaTime;

        float dt = Time.deltaTime * Mathf.Max(0.5f, blendSpeed);
        _wIdle = Mathf.MoveTowards(_wIdle, currentState == ArchitectAnimState.Idle ? 1f : 0f, dt);
        _wTalk = Mathf.MoveTowards(_wTalk, currentState == ArchitectAnimState.Talking ? 1f : 0f, dt);
        _wOffer = Mathf.MoveTowards(_wOffer, currentState == ArchitectAnimState.OfferHand ? 1f : 0f, dt);

        float sum = _wIdle + _wTalk + _wOffer;
        if (sum > 0.0001f)
        {
            _wIdle /= sum;
            _wTalk /= sum;
            _wOffer /= sum;
        }
        else
        {
            _wIdle = 1f;
        }

        float b = Mathf.Sin(_time * breathSpeed);
        float bSlow = Mathf.Sin(_time * 0.52f);
        float bTalk = Mathf.Sin(_time * 3.1f);
        float bTalkAlt = Mathf.Sin(_time * 2.15f + 1.1f);
        float bHover = Mathf.Sin(_time * 1.8f);

        // Spine root subtle bob
        if (_spine != null)
        {
            float bob = (b * 0.008f) * _wIdle + (bTalk * 0.005f) * _wTalk + (b * 0.006f) * _wOffer;
            _spine.localPosition = _bindSpinePos + new Vector3(0f, bob, 0f);
            float spineYaw = (bSlow * 2.5f) * _wIdle + (bTalkAlt * 3.5f) * _wTalk + (-4f) * _wOffer;
            ApplyRootAxisRotation(_spine, _bindSpineRot, 0f, spineYaw, 0f);
        }

        // Torso breathing & lean
        float torsoPitch = (b * 1.4f) * _wIdle
                         + (talkLeanForwardAngle + bTalk * 2.5f) * _wTalk
                         + (talkLeanForwardAngle * 1.15f + b * 1.0f) * _wOffer;
        float torsoRoll = (bSlow * 1.6f) * _wIdle + (bTalkAlt * 2.0f) * _wTalk + (1.5f) * _wOffer;
        ApplyRootAxisRotation(_spine1, _bindSpine1Rot, torsoPitch * 0.35f, 0f, torsoRoll * 0.3f);
        ApplyRootAxisRotation(_spine2, _bindSpine2Rot, torsoPitch * 0.65f, 0f, torsoRoll * 0.5f);
        ApplyRootAxisRotation(_spine3, _bindSpine3Rot, torsoPitch * 0.85f, 0f, torsoRoll * 0.7f);
        ApplyRootAxisRotation(_spine4, _bindSpine4Rot, (-torsoPitch * 0.3f), 0f, 0f);

        // Head: eerie slow tilt in Idle, attentive nods in Talking, poised downward tilt in OfferHand
        float headPitch = (2f + Mathf.Sin(_time * 0.75f) * 3.5f) * _wIdle
                        + (-talkLeanForwardAngle * 0.45f + bTalk * 3.5f) * _wTalk
                        + (3.5f + b * 1.5f) * _wOffer;
        float headYaw = (Mathf.Sin(_time * 0.41f) * 6f) * _wIdle
                      + (bTalkAlt * 5f) * _wTalk
                      + (-3f) * _wOffer;
        float headRoll = (Mathf.Sin(_time * 0.63f) * idleTiltAmount) * _wIdle
                       + (bSlow * 4.5f) * _wTalk
                       + (11f + bSlow * 2f) * _wOffer;
        ApplyRootAxisRotation(_head, _bindHeadRot, headPitch, headYaw, headRoll);

        // Left arm: relaxed at side during Idle & OfferHand, expressive gesture during Talking
        float relax = armRelaxDownAngle;
        float armLPitch = (b * 1.8f) * _wIdle
                        + (-26f - Mathf.Abs(bTalk) * 14f * gestureIntensity) * _wTalk
                        + (4f + b * 1.5f) * _wOffer;
        float armLYaw = (2f) * _wIdle
                      + (12f + bTalkAlt * 10f * gestureIntensity) * _wTalk
                      + (3f) * _wOffer;
        float armLRoll = (-relax - b * 1.2f) * _wIdle
                       + (-relax + 8f + bTalk * 6f * gestureIntensity) * _wTalk
                       + (-relax - 2f) * _wOffer;

        float forearmLPitch = (-8f + b * 2f) * _wIdle
                            + (-42f + bTalkAlt * 16f * gestureIntensity) * _wTalk
                            + (-10f) * _wOffer;
        float forearmLYaw = (10f * _wTalk);
        float handLRoll = (8f * _wIdle) + (18f + bTalk * 12f) * _wTalk + (6f * _wOffer);

        ApplyRootAxisRotation(_shoulderL, _bindShoulderLRot, 0f, 0f, (b * 1.5f) * _wIdle + (4f * _wTalk));
        ApplyRootAxisRotation(_upperArmL, _bindUpperArmLRot, armLPitch, armLYaw, armLRoll);
        ApplyRootAxisRotation(_forearmL, _bindForearmLRot, forearmLPitch, forearmLYaw, 0f);
        ApplyRootAxisRotation(_handL, _bindHandLRot, 0f, 0f, handLRoll);

        // Right arm: relaxed at side in Idle, expressive in Talking, extended forward in OfferHand
        float armRPitch = (-b * 1.8f) * _wIdle
                        + (-22f - Mathf.Abs(bTalkAlt) * 14f * gestureIntensity) * _wTalk
                        + (-64f + bHover * 3.5f) * _wOffer;
        float armRYaw = (-2f) * _wIdle
                      + (-10f - bTalk * 10f * gestureIntensity) * _wTalk
                      + (10f) * _wOffer;
        float armRRoll = (relax + b * 1.2f) * _wIdle
                       + (relax - 8f - bTalkAlt * 6f * gestureIntensity) * _wTalk
                       + (relax - 18f) * _wOffer;

        float forearmRPitch = (-8f - b * 2f) * _wIdle
                            + (-38f - bTalk * 14f * gestureIntensity) * _wTalk
                            + (-16f + bHover * 3f) * _wOffer;
        float forearmRYaw = (-10f * _wTalk) + (-14f * _wOffer);
        float handRPitch = (-12f * _wOffer);
        float handRRoll = (-8f * _wIdle) + (-18f - bTalkAlt * 12f) * _wTalk + (-22f * _wOffer);

        ApplyRootAxisRotation(_shoulderR, _bindShoulderRRot, 0f, 0f, (-b * 1.5f) * _wIdle + (-4f * _wTalk) + (6f * _wOffer));
        ApplyRootAxisRotation(_upperArmR, _bindUpperArmRRot, armRPitch, armRYaw, armRRoll);
        ApplyRootAxisRotation(_forearmR, _bindForearmRRot, forearmRPitch, forearmRYaw, 0f);
        ApplyRootAxisRotation(_handR, _bindHandRRot, handRPitch, 0f, handRRoll);
    }

    private void CacheBones()
    {
        _spine = FindBone("spine");
        _spine1 = FindBone("spine.001");
        _spine2 = FindBone("spine.002");
        _spine3 = FindBone("spine.003");
        _spine4 = FindBone("spine.004");
        _head = FindBone("spine.006");

        _shoulderL = FindBone("shoulder.L");
        _upperArmL = FindBone("upper_arm.L");
        _forearmL = FindBone("forearm.L");
        _handL = FindBone("hand.L");

        _shoulderR = FindBone("shoulder.R");
        _upperArmR = FindBone("upper_arm.R");
        _forearmR = FindBone("forearm.R");
        _handR = FindBone("hand.R");

        if (_spine != null)
        {
            _bindSpinePos = _spine.localPosition;
            _bindSpineRot = _spine.localRotation;
        }
        if (_spine1 != null) _bindSpine1Rot = _spine1.localRotation;
        if (_spine2 != null) _bindSpine2Rot = _spine2.localRotation;
        if (_spine3 != null) _bindSpine3Rot = _spine3.localRotation;
        if (_spine4 != null) _bindSpine4Rot = _spine4.localRotation;
        if (_head != null) _bindHeadRot = _head.localRotation;

        if (_shoulderL != null) _bindShoulderLRot = _shoulderL.localRotation;
        if (_upperArmL != null) _bindUpperArmLRot = _upperArmL.localRotation;
        if (_forearmL != null) _bindForearmLRot = _forearmL.localRotation;
        if (_handL != null) _bindHandLRot = _handL.localRotation;

        if (_shoulderR != null) _bindShoulderRRot = _shoulderR.localRotation;
        if (_upperArmR != null) _bindUpperArmRRot = _upperArmR.localRotation;
        if (_forearmR != null) _bindForearmRRot = _forearmR.localRotation;
        if (_handR != null) _bindHandRRot = _handR.localRotation;

        _initialized = true;
    }

    private Transform FindBone(string boneName)
    {
        var all = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == boneName)
                return all[i];
        }
        return null;
    }

    private void ApplyRootAxisRotation(Transform bone, Quaternion bindLocalRot, float pitchDeg, float yawDeg, float rollDeg)
    {
        if (bone == null || bone.parent == null) return;

        Vector3 localRight = bone.parent.InverseTransformDirection(transform.right);
        Vector3 localUp = bone.parent.InverseTransformDirection(transform.up);
        Vector3 localForward = bone.parent.InverseTransformDirection(transform.forward);

        Quaternion delta = Quaternion.AngleAxis(yawDeg, localUp)
                         * Quaternion.AngleAxis(pitchDeg, localRight)
                         * Quaternion.AngleAxis(rollDeg, localForward);

        bone.localRotation = delta * bindLocalRot;
    }
}
