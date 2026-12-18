using System.Collections.Generic;
using UnityEngine;

namespace KidGame.Interface
{
    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "Level Select/Level Database")]
    public class LevelDatabase : ScriptableObject
    {
        public List<LevelData> allLevels = new List<LevelData>();

        public List<LevelData> GetLevelsForAgeGroup(AgeGroup ageGroup)
        {
            List<LevelData> filtered = new List<LevelData>();
            if (allLevels == null) return filtered;

            foreach (LevelData level in allLevels)
            {
                if (level != null && level.targetAgeGroup == ageGroup)
                {
                    filtered.Add(level);
                }
            }

            filtered.Sort((a, b) => a.levelNumber.CompareTo(b.levelNumber));
            return filtered;
        }
    }
}