
using UnityEngine;

namespace VRRange.Interaction
{
    public interface IGrabbable
    {
        Transform Transform { get; }
        bool CanBeGrabbedBy(VRHandGrabber hand, bool isSecondary);
        void OnGrabbed(VRHandGrabber hand, bool isSecondary);
        void OnReleased(VRHandGrabber hand, Vector3 linearVelocity, Vector3 angularVelocity);
        void OnPrimaryAction(bool isPressed, bool justPressed);
        void OnSecondaryAction();
        // Transform Transform { get; }
        // bool CanBeGrabbedBy(VRHandGrabber hand, bool isSecondary);
        // //void OnGrabbed(VRHandGrabber hand, bool isSecondary);
        // void OnReleased(VRHandGrabber hand, Vector3 linearVelocity, Vector3 angularVelocity);
        // void OnPrimaryAction(bool isPressed, bool justPressed);
        // void OnSecondaryAction();
    }
}
