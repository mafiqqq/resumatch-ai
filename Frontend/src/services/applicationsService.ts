const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "http://localhost:5076";

export type ApplicationStatus = "Pending" | "Processing" | "Completed" | "Failed";

export interface CreateApplicationRequest {
  jobTitle: string;
  companyName: string;
  jobDescription: string;
}

export interface CreateApplicationResponse {
  applicationId: string;
  status: ApplicationStatus;
}

export interface JobApplicationDetail {
  id: string;
  jobTitle: string;
  companyName: string;
  jobDescription: string;
  status: string;
  createdAt: string;
}

export interface JobApplicationListItem {
  id: string;
  jobTitle: string | null;
  companyName: string | null;
  status: string;
  createdAt: string;
  jobDescription?: string;
}

const JSON_HEADERS: HeadersInit = { "Content-Type": "application/json" };

export const applicationsService = {
  baseUrl: API_BASE_URL,

  async create(data: CreateApplicationRequest): Promise<CreateApplicationResponse> {
    console.log("Creating application with data:", JSON.stringify(data));
    const res = await fetch(`${API_BASE_URL}/api/applications`, {
      method: "POST",
      headers: JSON_HEADERS,
      credentials: "include",
      body: JSON.stringify(data),
    });
    if (res.status === 401) throw Object.assign(new Error("Unauthorized"), { status: 401 });
    if (!res.ok) {
      const text = await res.text();
      throw Object.assign(new Error(text || `Request failed (${res.status})`), { status: res.status });
    }
    return res.json();
  },

  streamUrl(applicationId: string): string {
    return `${API_BASE_URL}/api/applications/${applicationId}/status/stream`;
  },

  resumeViewUrl(applicationId: string): string {
    return `${API_BASE_URL}/api/applications/${applicationId}/resume/view`;
  },

  /**
   * Triggers a download by fetching with the auth cookie, then saving the blob.
   */
  async download(applicationId: string, kind: "resume" | "cover-letter"): Promise<void> {
    const url = `${API_BASE_URL}/api/applications/${applicationId}/${kind}/download`;
    const res = await fetch(url, { credentials: "include" });
    if (res.status === 401) throw Object.assign(new Error("Unauthorized"), { status: 401 });
    if (res.status === 409) throw Object.assign(new Error("Not ready"), { status: 409 });
    if (!res.ok) throw Object.assign(new Error(`Download failed (${res.status})`), { status: res.status });

    const blob = await res.blob();
    const fileName = kind === "resume" ? "resume.pdf" : "cover-letter.docx";
    const blobUrl = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = blobUrl;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(blobUrl);
  },

  async list(): Promise<JobApplicationListItem[]> {
    const res = await fetch(`${API_BASE_URL}/api/applications`, {
      headers: JSON_HEADERS,
      credentials: "include",
    });
    if (res.status === 401) throw Object.assign(new Error("Unauthorized"), { status: 401 });
    if (!res.ok) throw new Error(`Failed to load applications (${res.status})`);
    return res.json();
  },

  async getById(applicationId: string): Promise<JobApplicationDetail> {
    const res = await fetch(`${API_BASE_URL}/api/applications/${applicationId}`, {
      headers: JSON_HEADERS,
      credentials: "include",
    });
    if (res.status === 401) throw Object.assign(new Error("Unauthorized"), { status: 401 });
    if (!res.ok) throw Object.assign(new Error(`Failed to load application (${res.status})`), { status: res.status });
    return res.json();
  },

  async updateStatus(applicationId: string, status: string): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/api/applications/${applicationId}/status`, {
      method: "PATCH",
      headers: JSON_HEADERS,
      credentials: "include",
      body: JSON.stringify({ status }),
    });
    if (res.status === 401) throw Object.assign(new Error("Unauthorized"), { status: 401 });
    if (!res.ok) throw new Error(`Failed to update status (${res.status})`);
  },
};
