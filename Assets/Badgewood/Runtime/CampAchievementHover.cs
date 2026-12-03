using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Badgewood
{
    public sealed class CampAchievementHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Action show;
        public void OnPointerEnter(PointerEventData data) { show?.Invoke(); }
        public void OnSelect(BaseEventData data) { show?.Invoke(); }
    }
}
