using System.Collections.Generic;
using UnityEngine;

namespace UmbraMenu.Menus
{
    public class ViewStats : Menu
    {
        private static readonly IMenu viewStats = new NormalMenu(9, new Rect(1626, 457, 20, 20), "VIEW STATS MENU");

        private static float playerDamage, playerCrit, playerAttackSpeed, playerArmor, playerRegen, playerMoveSpeed, playerExperience;
        private static int playerMaxJumpCount, playerKillCount;
        private float nextRefresh;

        public static Button damageStat;
        public static Button critStat;
        public static Button attackSpeedStat;
        public static Button armorStat;
        public static Button regenStat;
        public static Button moveSpeedStat;
        public static Button jumpCountStat;
        public static Button experienceStat;
        public static Button killsStat;

        public ViewStats() : base(viewStats)
        {
            if (UmbraMenu.characterCollected)
            {
                damageStat = new Button(new TextButton(this, 1, $"DAMAGE : {playerDamage}"));
                critStat = new Button(new TextButton(this, 2, $"CRIT : {playerCrit}"));
                attackSpeedStat = new Button(new TextButton(this, 3, $"ATTACK SPEED : {playerAttackSpeed}"));
                armorStat = new Button(new TextButton(this, 4, $"ARMOR : {playerArmor}"));
                regenStat = new Button(new TextButton(this, 5, $"REGEN : {playerRegen}"));
                moveSpeedStat = new Button(new TextButton(this, 6, $"MOVE SPEED : {playerMoveSpeed}"));
                jumpCountStat = new Button(new TextButton(this, 7, $"JUMP COUNT : {playerMaxJumpCount}"));
                experienceStat = new Button(new TextButton(this, 8, $"EXPERIENCE : {playerExperience}"));
                killsStat = new Button(new TextButton(this, 9, $"KILLS: {playerKillCount}"));

                AddButtons(new List<Button>()
                {
                    damageStat,
                    critStat,
                    attackSpeedStat,
                    armorStat,
                    regenStat,
                    moveSpeedStat,
                    jumpCountStat,
                    experienceStat,
                    killsStat
                });
                SetActivatingButton(Utility.FindButtonById(8, 7));
                SetPrevMenuId(8);
            }
        }

        internal override void OnShown() => nextRefresh = 0;

        public override void Draw()
        {
            if (!IsEnabled()) return;
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + .1f;
                UpdateViewStats();
            }
            SetWindow();
            base.Draw();
        }

        public static void UpdateViewStats()
        {
            var body = UmbraMenu.LocalPlayerBody;
            if (!UmbraMenu.viewStatsMenu.IsEnabled() || !UmbraMenu.characterCollected || !body) return;

            UpdateStat(damageStat, "DAMAGE : ", ref playerDamage, body.damage);
            UpdateStat(critStat, "CRIT : ", ref playerCrit, body.crit);
            UpdateStat(attackSpeedStat, "ATTACK SPEED : ", ref playerAttackSpeed, body.attackSpeed);
            UpdateStat(armorStat, "ARMOR : ", ref playerArmor, body.armor);
            UpdateStat(regenStat, "REGEN : ", ref playerRegen, body.regen);
            UpdateStat(moveSpeedStat, "MOVE SPEED : ", ref playerMoveSpeed, body.moveSpeed);
            UpdateStat(jumpCountStat, "JUMP COUNT : ", ref playerMaxJumpCount, body.maxJumpCount);
            UpdateStat(experienceStat, "EXPERIENCE : ", ref playerExperience, body.experience);
            UpdateStat(killsStat, "KILLS: ", ref playerKillCount, body.killCountServer);
        }

        private static void UpdateStat<T>(Button row, string label, ref T previous, T value)
        {
            if (row == null || EqualityComparer<T>.Default.Equals(previous, value)) return;
            previous = value;
            row.SetText(label + value);
        }
    }
}
