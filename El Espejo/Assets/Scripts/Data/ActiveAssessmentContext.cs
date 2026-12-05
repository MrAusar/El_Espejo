using UnityEngine;

public static class ActiveAssessmentContext
{
    private static string selectedID;
    private static UserSessionManager selectedSession;
    private static int selectedSessionVersion;
    internal static bool IsTransitioning { get; private set; }

    public static string ActiveID => !IsTransitioning && selectedSession != null &&
        selectedSession.SessionVersion == selectedSessionVersion ? selectedID : null;
    public static bool HasSelection => ActiveID != null;
    internal static int Version { get; private set; }
    internal static string ResponseID => ActiveID;

    // Only AssessmentContextCoordinator commits a prepared transition.
    internal static void BeginTransition()
    {
        IsTransitioning = true;
        Version++;
    }

    internal static void CompleteTransition(string id, UserSessionManager session, int sessionVersion)
    {
        selectedID = id;
        selectedSession = session;
        selectedSessionVersion = sessionVersion;
        IsTransitioning = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        selectedID = null;
        selectedSession = null;
        selectedSessionVersion = 0;
        IsTransitioning = false;
        Version = 0;
    }
}
