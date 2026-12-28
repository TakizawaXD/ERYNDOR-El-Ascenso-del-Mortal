using System;
using System.Collections;

namespace WoodsGame
{
    public static partial class Account
    {
        /// <summary>A session token that is still valid, for the live connection of co-op (null without a session or internet).</summary>
        public static void WithToken(Action<string> done) => Run(WithTokenCo(done));
        static IEnumerator WithTokenCo(Action<string> done)
        {
            bool ok = false;
            yield return EnsureToken(o => ok = o);
            done(ok ? _access : null);
        }
    }
}
