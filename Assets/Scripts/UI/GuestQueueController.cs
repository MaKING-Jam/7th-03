using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Displays the guests supplied by GameFlow after the morning newspaper closes.
[DisallowMultipleComponent]
public sealed class GuestQueueController : MonoBehaviour
{
    [SerializeField] private GameFlow gameFlow;
    [SerializeField] private GuestView guestView;
    [SerializeField] private GuestInterviewController interviewController;
    [SerializeField] private SpriteCatalog spriteCatalog;

    private List<GuestData> guests = new List<GuestData>();
    private GuestData currentGuest;
    private int index;
    private GuestShutter shutter;
    private Coroutine shutterRoutine;

    private void OnEnable()
    {
        if (gameFlow == null || interviewController == null)
        {
            Debug.LogError("[GuestQueue] Connect GameFlow and GuestInterviewController.", this);
            return;
        }
        gameFlow.DayStarted += HandleDayStarted;
        gameFlow.ResultReported += HandleResultReported;
    }

    private void OnDisable()
    {
        if (shutterRoutine != null) StopCoroutine(shutterRoutine);
        shutterRoutine = null;
        if (gameFlow != null)
        {
            gameFlow.DayStarted -= HandleDayStarted;
            gameFlow.ResultReported -= HandleResultReported;
        }
        currentGuest = null;
    }

    private void HandleDayStarted(int day, List<GuestData> order)
    {
        guests = new List<GuestData>(order);
        index = 0;
        ShowNext();
    }

    private void ShowNext()
    {
        if (index >= guests.Count) return;
        GuestData guest = guests[index];
        currentGuest = guest;
        if (guest.isMaster)
        {
            interviewController.BeginGuest(guest);
            return;
        }

        if (guestView == null)
        {
            Debug.LogError("[GuestQueue] Regular guests require a GuestView.", this);
            return;
        }
        guestView.SetGuestData(guest, spriteCatalog);
        guestView.PlayEnter(() =>
        {
            if (this != null && isActiveAndEnabled && currentGuest == guest)
                interviewController.BeginGuest(guest);
        });
    }

    private void HandleResultReported(GuestResult result)
    {
        if (currentGuest == null || result.guest != currentGuest) return;
        currentGuest = null;
        interviewController.BeginGuest(null);
        index++;

        if (result.decision == GuestData.Decision.Capture && guestView != null && guestView.WindowRect != null)
        {
            if (shutter == null)
            {
                shutter = gameObject.AddComponent<GuestShutter>();
                shutter.Initialize(guestView.WindowRect);
            }
            shutterRoutine = StartCoroutine(ChangeWithShutter());
            return;
        }

        if (guestView == null || guestView.Data == null)
        {
            if (gameFlow.IsDayRunning) ShowNext();
            return;
        }
        System.Action afterExit = () =>
        {
            if (this != null && isActiveAndEnabled && gameFlow.IsDayRunning)
                ShowNext();
        };
        if (result.decision == GuestData.Decision.Reject || result.decision == GuestData.Decision.Left)
            guestView.PlayExitLeft(afterExit);
        else
            guestView.PlayExit(afterExit);
    }

    private IEnumerator ChangeWithShutter()
    {
        yield return shutter.Close();
        guestView.SetGuestData(null);
        GuestData next = null;
        if (gameFlow.IsDayRunning && index < guests.Count)
        {
            next = guests[index];
            currentGuest = next;
            if (!next.isMaster) guestView.SetGuestData(next, spriteCatalog);
        }
        yield return new WaitForSecondsRealtime(0.15f);
        yield return shutter.Open();
        shutterRoutine = null;
        if (next != null && gameFlow.IsDayRunning) interviewController.BeginGuest(next);
    }
}