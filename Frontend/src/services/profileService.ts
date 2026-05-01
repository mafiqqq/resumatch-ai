const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "http://localhost:5076";

const JSON_HEADERS: HeadersInit = { "Content-Type": "application/json" };
const CREDENTIALS: RequestCredentials = "include";

async function handleResponse<T>(res: Response): Promise<T> {
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || `Request failed (${res.status})`);
  }
  return res.json();
}

// ── Types ──────────────────────────────────────

export interface WorkExperienceDto {
  id: string;
  jobTitle: string;
  companyName: string;
  bulletPoints: string[];
  startMonth: number;
  startYear: number;
  endMonth: number | null;
  endYear: number | null;
  isCurrent: boolean;
}

export interface EducationDto {
  id: string;
  programmeName: string;
  institutionName: string;
  startMonth: number;
  startYear: number;
  endMonth: number | null;
  endYear: number | null;
}

export interface UserProfileDto {
  id: string;
  fullName: string;
  email: string;
  phone: string;
  summary: string;
  skills: string[];
  workExperiences: WorkExperienceDto[];
  educations: EducationDto[];
}

export interface BasicInfoDto {
  fullName: string;
  email: string;
  phone: string;
}

// ── API calls ──────────────────────────────────

export const profileService = {
  async getProfile(): Promise<UserProfileDto> {
    const res = await fetch(`${API_BASE_URL}/api/profile`, {
      headers: JSON_HEADERS, credentials: CREDENTIALS,
    });
    return handleResponse<UserProfileDto>(res);
  },

  async updateBasicInfo(data: BasicInfoDto): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/profile/basic-info`, {
      method: "PUT",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error(await res.text() || "Failed to update profile");
  },

  async updateSummary(profileId: string, summary: string): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/profile/summary`, {
      method: "PUT",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
      body: JSON.stringify({ summary }),
    });
    if (!res.ok) throw new Error(await res.text() || "Failed to save summary");
  },

  async updateSkills(skills: string[]): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/profile/skills`, {
      method: "PUT",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
      body: JSON.stringify({ skills }),
    });
    if (!res.ok) throw new Error(await res.text() || "Failed to save skills");
  },

  // ── Work Experience ──

  async createExperience(data: Omit<WorkExperienceDto, "id">): Promise<WorkExperienceDto> {
    const res = await fetch(`${API_BASE_URL}/api/profile/experiences`, {
      method: "POST",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
      body: JSON.stringify(data),
    });
    return handleResponse<WorkExperienceDto>(res);
  },

  async updateExperience(id: string, data: Omit<WorkExperienceDto, "id">): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/profile/experiences/${id}`, {
      method: "PUT",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error(await res.text() || "Failed to save experience");
  },

  async deleteExperience(id: string): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/profile/experiences/${id}`, {
      method: "DELETE",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
    });
    if (!res.ok) throw new Error(await res.text() || "Failed to delete experience");
  },

  // ── Education ──

  async createEducation(data: Omit<EducationDto, "id">): Promise<EducationDto> {
    const res = await fetch(`${API_BASE_URL}/api/profile/education`, {
      method: "POST",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
      body: JSON.stringify(data),
    });
    return handleResponse<EducationDto>(res);
  },

  async updateEducation(id: string, data: Omit<EducationDto, "id">): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/profile/education/${id}`, {
      method: "PUT",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error(await res.text() || "Failed to save education");
  },

  async deleteEducation(id: string): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/profile/education/${id}`, {
      method: "DELETE",
      headers: JSON_HEADERS, credentials: CREDENTIALS,
    });
    if (!res.ok) throw new Error(await res.text() || "Failed to delete education");
  },
};
