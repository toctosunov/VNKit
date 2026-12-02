using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VNKit
{
    /// <summary>
    /// Owns the backlog's rows. Same pooled pattern as <see cref="VNChoicePresenter"/>: rows are
    /// instantiated lazily and reused (shown/hidden, never destroyed), so reopening a long backlog
    /// repeatedly doesn't churn the GC. Read-only - this is history to look at, not a time machine.
    /// </summary>
    public class VNBacklogPresenter
    {
        readonly RectTransform content;
        readonly TMP_Text template;
        readonly List<TMP_Text> pool = new List<TMP_Text>();

        public VNBacklogPresenter(RectTransform content, TMP_Text template)
        {
            this.content = content;
            this.template = template;
            if (template != null) template.gameObject.SetActive(false);
        }

        /// <summary>Repopulates the pool from the given entries, oldest first (so a ScrollRect
        /// anchored to the bottom naturally shows the most recent line).</summary>
        public void Show(IReadOnlyList<VNBacklogEntry> entries)
        {
            Clear();
            if (content == null || template == null || entries == null) return;

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var row = GetFromPool(i);
                row.gameObject.SetActive(true);
                row.text = string.IsNullOrEmpty(e.speaker) ? e.text : $"<b>{e.speaker}:</b> {e.text}";
            }
        }

        TMP_Text GetFromPool(int index)
        {
            while (pool.Count <= index)
            {
                var row = Object.Instantiate(template, content);
                pool.Add(row);
            }
            return pool[index];
        }

        /// <summary>Hides every pooled row. Cheap: no Destroy, safe to call before every Show().</summary>
        public void Clear()
        {
            for (int i = 0; i < pool.Count; i++)
                pool[i].gameObject.SetActive(false);
        }
    }
}
