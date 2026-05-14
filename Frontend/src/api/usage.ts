const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "http://localhost:5076";

export interface UsageStatus {
  generationCount: number;
  dailyLimit: number;
  remaining: number;
  resetsAtUtcMidnight: boolean;
}

const JSON_HEADERS: HeadersInit = { "Content-Type": "application/json" };

export async function getTodayUsage(): Promise<UsageStatus> {
  const res = await fetch(`${API_BASE_URL}/api/applications/usage/today`, {
    headers: JSON_HEADERS,
    credentials: "include",
  });
  if (res.status === 401) {
    throw Object.assign(new Error("Unauthorized"), { status: 401 });
  }
  if (!res.ok) {
    const text = await res.text();
    throw Object.assign(
      new Error(text || `Failed to load usage (${res.status})`),
      { status: res.status }
    );
  }
  return res.json();
}
