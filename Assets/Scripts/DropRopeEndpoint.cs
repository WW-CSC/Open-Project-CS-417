using UnityEngine;
using UnityEngine.Animations;

public class DropRopeEndpoint : MonoBehaviour
{
    private ParentConstraint constraint;
    private Rigidbody rb;

    void Awake()
    {
        constraint = GetComponent<ParentConstraint>();
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (constraint.sourceCount > 0 && constraint.GetSource(0).sourceTransform == null)
        {
            constraint.constraintActive = false;
            rb.isKinematic = false;
            rb.useGravity = true;
            enabled = false;
        }
    }
}