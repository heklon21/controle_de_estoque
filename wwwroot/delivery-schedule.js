const storageKey = "controle-estoque.delivery-schedule";
const couriersStorageKey = "controle-estoque.delivery-couriers";
const meetingsStorageKey = "controle-estoque.agenda-meetings";
const tasksStorageKey = "controle-estoque.agenda-tasks";

function readStoredArray(key) {
    const stored = localStorage.getItem(key);
    if (!stored) {
        return [];
    }

    try {
        const parsed = JSON.parse(stored);
        return Array.isArray(parsed) ? parsed : [];
    } catch {
        return [];
    }
}

export function clearLegacy() {
    localStorage.removeItem(storageKey);
    localStorage.removeItem(couriersStorageKey);
    localStorage.removeItem(meetingsStorageKey);
    localStorage.removeItem(tasksStorageKey);
}

export function load() {
    return readStoredArray(storageKey)
        .filter(shift => shift && typeof shift === "object")
        .map(shift => {
            if (shift.turno || shift.Turno) {
                return shift;
            }

            const legacyTime = shift.time ?? shift.Time ?? "";
            const legacyHour = Number.parseInt(legacyTime.split(":")[0], 10);
            const turno = Number.isFinite(legacyHour) && (legacyHour < 6 || legacyHour >= 18)
                ? "Noite"
                : "Dia";

            return { ...shift, turno };
        });
}

export function loadCouriers() {
    return readStoredArray(couriersStorageKey)
        .filter(courier => typeof courier === "string");
}

export function loadMeetings() {
    return loadAgendaItems(meetingsStorageKey);
}

export function loadTasks() {
    return loadAgendaItems(tasksStorageKey);
}

function loadAgendaItems(storageKey) {
    return readStoredArray(storageKey)
        .filter(item => item && typeof item === "object")
        .map(item => {
            const participants = Array.isArray(item.participants)
                ? item.participants
                : Array.isArray(item.Participants)
                    ? item.Participants
                    : null;

            if (participants) {
                return {
                    ...item,
                    participants: participants.filter(participant => typeof participant === "string")
                };
            }

            const legacyParticipant = item.participant ?? item.Participant;
            return {
                ...item,
                participants: typeof legacyParticipant === "string" && legacyParticipant.trim()
                    ? [legacyParticipant]
                    : []
            };
        });
}
