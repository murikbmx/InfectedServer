using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using InfinityScript;

using static InfinityScript.GSCFunctions;

namespace InfectedServer
{
    public class InitializateClass
    {
        public InitializateClass()
        {
            PreCacheShader("specialty_carepackage_crate");
            PreCacheShader("iw5_cardicon_medkit");
            PreCacheShader("iw5_cardicon_juggernaut_a");

            PreCacheItem("at4_mp");
        }
    }
}
