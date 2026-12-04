using System;
using UnityEngine;

namespace MissionGrammar
{
    [Serializable]
    public class MissionRuleSettings
    {
        public MissionRuleScriptableObject rule;
        public bool activated;
        [Tooltip("Only used when the rule is activated.")]
        public int weight = 1;

        public MissionRuleSettings(MissionRuleScriptableObject rule, bool activated)
        {
            this.rule = rule;
            this.activated = activated;
        }
    }
}
