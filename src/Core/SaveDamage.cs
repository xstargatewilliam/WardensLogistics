using System;
using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Proteções para saves que já chegaram danificados (venham do mod ou não).
    /// Não consertam nada no save: só evitam o erro do jogo e dizem no log onde está o dano.
    /// </summary>
    internal static class SaveDamage
    {
        private static readonly HashSet<int> Reported = new HashSet<int>();

        /// <summary>
        /// Objetos que mostram o próprio conteúdo (vasos, expositores) pedem o inventário ao
        /// carregar. Se o inventário ligado ao objeto não existe mais no save, o jogo entrega
        /// null e quebra em OnInventoryModified. Aqui o objeto fica sem mostrar o conteúdo e o
        /// log diz qual é, para achar a causa.
        /// </summary>
        [HarmonyPatch(typeof(InventoryShowContent), "RegisterToInventory")]
        private static class ShowContentMissingInventory
        {
            private static bool Prefix(InventoryShowContent __instance, Inventory inventory)
            {
                if (inventory != null) return true;
                try { Report(__instance); }
                catch (Exception e) { Plugin.Log.LogWarning("[Save] missing inventory: " + e.Message); }
                return false;
            }
        }

        private static void Report(Component where)
        {
            if (where == null) return;
            var woa = where.GetComponentInParent<WorldObjectAssociated>();
            var wo = woa != null ? woa.GetWorldObject() : null;
            int key = wo != null ? wo.GetId() : where.GetInstanceID();
            if (!Reported.Add(key)) return;
            Vector3 p = where.transform.position;
            string what = wo != null
                ? $"{wo.GetGroup()?.GetId() ?? "?"} (id {wo.GetId()}, linked inventory {wo.GetLinkedInventoryId()})"
                : where.gameObject.name;
            Plugin.Log.LogWarning($"[Save] {what} at ({p.x:0}, {p.y:0}, {p.z:0}) points to an inventory that does not exist in this save. " +
                "The game would throw an error here; its contents are not shown. Please report this line.");
        }
    }
}
