using GoldMineFrontier.Core;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Haul jobs for trucks (STEP 080, developer decisions: an Auto haul switch per truck; a truck on auto haul takes the top transport
    /// request, loads, unloads at the crusher and comes back, again and again). Set on <see cref="VehicleSystem.Hauls"/> by the
    /// logistics system and read by the workers' trucks — both may use Vehicles, but not each other (PROJECT_STRUCTURE 4.2).
    /// (트럭 운송 일 연결: 자동 운송 켜기/끄기, 요청 맡기·배달 완료·되돌리기 — 물류 시스템이 끼워 넣음)
    /// </summary>
    public interface IHaulDispatch
    {
        /// <summary>True when the truck's Auto haul switch is on.</summary>
        bool IsAutoHaul(GameId truckId);

        /// <summary>Switches Auto haul on or off; false for something that is not an owned dump truck.</summary>
        bool SetAutoHaul(GameId truckId, bool on);

        /// <summary>The truck takes the top waiting request; false when there is none or it already has one.</summary>
        bool TryTakeJob(GameId truckId);

        /// <summary>True while the truck carries a request (even one cancelled since — see <see cref="IsJobCancelled"/>).</summary>
        bool HasJob(GameId truckId);

        /// <summary>True when the truck's request was cancelled (or is gone) while it carried it.</summary>
        bool IsJobCancelled(GameId truckId);

        /// <summary>The truck delivered its load: the request is done and leaves the list (a cancelled one is just forgotten).</summary>
        void CompleteJob(GameId truckId);

        /// <summary>The truck cannot carry it on (broken, out of fuel, operator out, cancelled): the request waits in the list again.</summary>
        void ReleaseJob(GameId truckId);

        /// <summary>Forgets every truck's job (new game, after loading — requests are saved as waiting).</summary>
        void ClearJobs();
    }
}
