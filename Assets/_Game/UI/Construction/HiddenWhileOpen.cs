using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Hides HUD objects while a window is open and shows them again exactly as they were (STEP 092), so an object that was already
    /// hidden — like the development Grid button in a release build — stays hidden. (창이 열린 동안 숨기고, 닫을 때 원래 상태로)
    /// </summary>
    public sealed class HiddenWhileOpen
    {
        private readonly List<GameObject> _hidden = new List<GameObject>();

        /// <summary>Hides every active object given (once; call <see cref="Restore"/> before hiding again).</summary>
        public void Hide(GameObject first, IEnumerable<GameObject> others)
        {
            Add(first);
            if (others != null)
            {
                foreach (GameObject target in others)
                {
                    Add(target);
                }
            }
        }

        /// <summary>Shows again the objects this hid.</summary>
        public void Restore()
        {
            foreach (GameObject target in _hidden)
            {
                if (target != null)
                {
                    target.SetActive(true);
                }
            }
            _hidden.Clear();
        }

        private void Add(GameObject target)
        {
            if (target != null && target.activeSelf && !_hidden.Contains(target))
            {
                target.SetActive(false);
                _hidden.Add(target);
            }
        }
    }
}
