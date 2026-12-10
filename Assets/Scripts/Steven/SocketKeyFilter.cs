using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Venatio
{
    /// <summary>Lets a socket accept only things whose root VerbKey matches (the muzzle only takes the bayonet).</summary>
    [RequireComponent(typeof(XRSocketInteractor))]
    public class SocketKeyFilter : MonoBehaviour, IXRSelectFilter, IXRHoverFilter
    {
        public string key = "Bayonet";

        public bool canProcess => isActiveAndEnabled;

        void Start()
        {
            var socket = GetComponent<XRSocketInteractor>();
            socket.selectFilters.Add(this);
            socket.hoverFilters.Add(this);
        }

        bool Matches(IXRInteractable interactable)
        {
            var k = interactable.transform.GetComponent<VerbKey>();
            return k != null && k.key == key;
        }

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) { return Matches(interactable); }

        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) { return Matches(interactable); }
    }
}
