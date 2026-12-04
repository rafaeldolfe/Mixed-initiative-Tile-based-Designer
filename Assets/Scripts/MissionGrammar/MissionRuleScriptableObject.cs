using System;
using UnityEngine;

namespace MissionGrammar
{
    [Serializable]
    [CreateAssetMenu]
    public class MissionRuleScriptableObject : ScriptableObject
    {
        public bool isOriginalRule = true;
        [Header("Condition")]
        public FlatMissionGraph condition;

        [Header("Result")]
        public FlatMissionGraph result;

        internal MissionRule GetPlainClass()
        {
            var rule = new MissionRule
            {
                condition = condition.GetPlainClass(),
                result = result.GetPlainClass()
            };
            return rule;
        }
    }
}
