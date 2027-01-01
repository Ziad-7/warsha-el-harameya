using UnityEngine;

namespace Harameya.Gameplay.Impound
{
    /// <summary>
    /// Simple entry & exit facade for integrating "The Impound Yard / الحجز" into Director or any menu.
    /// Zero coupling to campaign menu or other units.
    /// </summary>
    public static class ImpoundSession
    {
        public const string PrefabResourcePath = "Film/ImpoundYard";

        public static GameObject LoadPrefab() => Resources.Load<GameObject>(PrefabResourcePath);

        public static ImpoundYardController Launch(ImpoundLaunchOptions options, Transform parent = null)
        {
            var prefab = LoadPrefab();
            GameObject instance = prefab
                ? Object.Instantiate(prefab, parent)
                : new GameObject("ImpoundYard", typeof(ImpoundYardController));
            if (!prefab && parent) instance.transform.SetParent(parent, false);

            var controller = instance.GetComponent<ImpoundYardController>() ?? instance.AddComponent<ImpoundYardController>();
            controller.BeginJob(options);
            return controller;
        }

        public static ImpoundResult Close(ImpoundYardController controller)
        {
            if (!controller) return default;
            var res = controller.Outcome == ImpoundOutcome.None ? controller.AbortJob() : controller.LastResult;
            Object.Destroy(controller.gameObject);
            return res;
        }
    }
}
