using UnityEngine;

namespace Saban.Visuals
{
    // Unity does not destroy a procedurally constructed sharedMesh with its MeshFilter.
    internal sealed class ToyMeshOwner : MonoBehaviour
    {
        private void OnDestroy()
        {
            if (TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                Destroy(filter.sharedMesh);
        }
    }
}
