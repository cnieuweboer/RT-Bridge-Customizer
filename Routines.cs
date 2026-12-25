using System.Collections.Generic;
namespace BridgeCustomizer {
 internal static class Routines {
  internal static readonly Dictionary<string, Motion[][]> Data = new Dictionary<string, Motion[][]> {
   {"3d3779", new Motion[][] { // Back_NPC_Throne (7)
     new Motion[] { new Motion("374c2d8a14a8d1b468c3f90c2866c8b9", 0.1f, 0.1f, 0.0f) },
   }},
   {"9227c9", new Motion[][] { // Back_NPC_Piligrim (6)
     new Motion[] { new Motion("6030b13b3f769ea48ad4092d86e724ac", 0.1f, 0.1f, 0.0f) },
   }},
   {"142b55", new Motion[][] { // Back_NPC_PiligrimPrayKnee (6)
     new Motion[] { new Motion("c2a1252c35a330c4cbe4f144ca0c484c", 0.1f, 0.1f, 0.0f), new Motion("7945beaf80c9cf44980c0ea9bcf7949f", 0.0f, 0.0f, 0.0f) },
   }},
   {"5365d0", new Motion[][] { // Back_NPC_Map (9)
     new Motion[] { new Motion("8d91ac09bd907cf499a96b7f615cd748", 0.1f, 0.1f, 0.0f) },
   }},
   {"6472ae", new Motion[][] { // Chaos_NPC_Cultist_Whisper (2)
     new Motion[] { new Motion("484d6d13b3ddcce438573d64e34a3f67", 0.1f, 0.1f, 0.0f), new Motion(0.4f, 1.0f), new Motion("484d6d13b3ddcce438573d64e34a3f67", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("434d7ebcc6156fa449a5254a7fce4d53", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("0aef86b5b7a9d80409f53814c1a612f4", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("faff774054905ac4fb1893318c352807", 0.1f, 0.1f, 6.666f) },
     new Motion[] { new Motion("a006b73432bb35b4c8b9bbcd16de643f", 0.1f, 0.1f, 6.666f) },
     new Motion[] { new Motion("484d6d13b3ddcce438573d64e34a3f67", 0.1f, 0.1f, 0.0f), new Motion(0.4f, 1.0f), new Motion("484d6d13b3ddcce438573d64e34a3f67", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("484d6d13b3ddcce438573d64e34a3f67", 0.1f, 0.1f, 0.0f), new Motion(0.4f, 1.0f), new Motion("484d6d13b3ddcce438573d64e34a3f67", 0.1f, 0.1f, 0.0f) },
   }},
   {"c1b054", new Motion[][] { // Chaos_NPC_Crew_Autogen (2)
     new Motion[] { new Motion("3d53ec33289dd67479615c1ba9de6f2d", 0.1f, 0.2f, 0.0f), new Motion("ccc1be8bf3bfeb84da12d87d8086958b", 0.1f, 0.1f, 0.0f) },
   }},
   {"84f392", new Motion[][] {new Motion[] { new Motion("aaa7f10b7de3c1e4fa1b6ee78b2a4ef1", 0.1f, 0.1f, 0.0f) }}},
   {"5c6ffc", new Motion[][] { // Chaos_NPC_Slave 1
     new Motion[] { new Motion("aaa7f10b7de3c1e4fa1b6ee78b2a4ef1", 0.1f, 0.1f, 0.0f) },
   }},
   {"65342b", new Motion[][] { // Chaos_NPC_Slave 3
     new Motion[] { new Motion("caf3d7166c7aef64d97b591b81e26039", 0.0f, 0.0f, 0.0f) },
   }},
   {"6d7ab1", new Motion[][] { // Chaos_NPC_Slave 2
     new Motion[] { new Motion("14017512d1ca1c442a717a58a58c094d", 0.3f, 0.3f, 0.0f) },
     new Motion[] { new Motion("fa0cab865cd2141469d681e6726dee36", 0.3f, 0.3f, 0.0f) },
     new Motion[] { new Motion("f42eb225598e5524b87bf92bc7ce89e9", 0.3f, 0.3f, 0.0f) },
     new Motion[] { new Motion("bca847c0f171f4f469fa97a6416934a7", 0.3f, 0.3f, 0.0f) },
     new Motion[] { new Motion("0f6566797efa2d5408d761458879e5d3", 0.3f, 0.3f, 0.0f) },
   }},
   {"2fb071", new Motion[][] { // Chaos_NPC_Slave 4
     new Motion[] { new Motion("c449986b99d54ca42a4583b39dcde3bc", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("4af6686bd4fd9ab44a2d16505408c1ec", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("4af6686bd4fd9ab44a2d16505408c1ec", 0.1f, 0.1f, 0.0f) },
   }},
   {"e8413f", new Motion[][] { // Chaos_NPC_Crew_Autogen (3)
     new Motion[] { new Motion("468e063874827724ea16f6130117e927", 0.1f, 0.1f, 0.0f) },
   }},
   {"0cb176", new Motion[][] { // Hope_CrewMemberNavy2 (12)
     new Motion[] { new Motion("310f242519b71a64abca57b2412765d8", 0.4f, 0.4f, 0.0f), new Motion(3.0f, 6.0f) },
   }},
   {"6e0f12", new Motion[][] { // Hope_CrewMemberNavy2 (2)
     new Motion[] { new Motion("f1d9e21b4a2878046851a68917deeb10", 0.1f, 0.1f, 0.0f) },
   }},
   {"905ce6", new Motion[][] { // Hope_CrewMemberNavy2 (1)
     new Motion[] { new Motion("310f242519b71a64abca57b2412765d8", 0.4f, 0.4f, 0.0f) },
     new Motion[] { new Motion("310f242519b71a64abca57b2412765d8", 0.4f, 0.4f, 0.0f) },
     new Motion[] { new Motion("5dff946099884e64183f9b6869455115", 0.4f, 0.4f, 0.0f) },
     new Motion[] { new Motion("2e89baa3f7b9e364d880b66e2a3c17e6", 0.4f, 0.4f, 0.0f) },
     new Motion[] { new Motion("4ee7a10fabfa6274e84a1713ee66c7d0", 0.4f, 0.4f, 0.0f) },
     new Motion[] { new Motion("e5d65ff72a1dc2a4b8709a6c4707a6aa", 0.4f, 0.4f, 0.0f) },
   }},
   {"1f0dab", new Motion[][] { // Hope_CrewMemberNavy2 (11)
     new Motion[] { new Motion("c6c62c7bd7f0711408da9b5ad2bab8ac", 0.3f, 0.3f, 0.0f) },
     new Motion[] { new Motion("2bf1ea14fa640374c8891ed310aae574", 0.3f, 0.3f, 0.0f) },
     new Motion[] { new Motion("f6055c2a3d1f723479b3ba03204cbd8f", 0.3f, 0.3f, 0.0f) },
     new Motion[] { new Motion("f42eb225598e5524b87bf92bc7ce89e9", 0.3f, 0.3f, 0.0f) },
   }},
   {"956fe3", new Motion[][] { // Hope_CrewMemberNavy2 (7)
     new Motion[] { new Motion("a237775f1a670924e8443504da1e3d19", 0.0f, 0.0f, 0.0f) },
   }},
   {"ac36c5", new Motion[][] { // Hope_CrewMemberNavy2 (8)
     new Motion[] { new Motion("5dff946099884e64183f9b6869455115", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("76a03f3662521274d86c495e6c6469a3", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("9f11ec98c7b1f734c8f72756c7b53435", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("3b56f85fe3e7b974ead39493e8e8f403", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("434d7ebcc6156fa449a5254a7fce4d53", 0.1f, 0.1f, 0.0f) },
   }},
   {"b1d54c", new Motion[][] { // Hope_CrewMemberNavy2 (13)
     new Motion[] { new Motion("5dff946099884e64183f9b6869455115", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("76a03f3662521274d86c495e6c6469a3", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("9f11ec98c7b1f734c8f72756c7b53435", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("3b56f85fe3e7b974ead39493e8e8f403", 0.1f, 0.1f, 0.0f) },
     new Motion[] { new Motion("434d7ebcc6156fa449a5254a7fce4d53", 0.1f, 0.1f, 0.0f) },
   }},
  };
 }
}
