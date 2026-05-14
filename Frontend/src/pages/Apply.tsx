import DashboardLayout from "@/components/DashboardLayout";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useEffect, useRef, useState } from "react";
import { ArrowRight, Download, Eye, X, Loader2, CheckCircle2, XCircle } from "lucide-react";
import { useNavigate } from "react-router-dom";
import { useToast } from "@/hooks/use-toast";
import {
  applicationsService,
  type ApplicationStatus,
} from "@/services/applicationsService";
import { UsageBadge } from "@/components/UsageBadge";

const MAX_DESC = 20000;

export default function Apply() {
  const [jobTitle, setJobTitle] = useState("");
  const [companyName, setCompanyName] = useState("");
  const [jobDesc, setJobDesc] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [applicationId, setApplicationId] = useState<string | null>(null);
  const [status, setStatus] = useState<ApplicationStatus | null>(null);

  const [previewOpen, setPreviewOpen] = useState(false);
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);

  const sourceRef = useRef<EventSource | null>(null);
  const navigate = useNavigate();
  const { toast } = useToast();

  // Cleanup SSE + blob url on unmount
  useEffect(() => {
    return () => {
      sourceRef.current?.close();
      if (previewUrl) URL.revokeObjectURL(previewUrl);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const descLen = jobDesc.length;
  const descOver = descLen > MAX_DESC;
  const formValid =
    jobTitle.trim().length > 0 &&
    companyName.trim().length > 0 &&
    jobDesc.trim().length > 0 &&
    !descOver;

  const handleAuthError = () => {
    toast({ title: "Session expired", description: "Please sign in again.", variant: "destructive" });
    localStorage.removeItem("isLoggedIn");
    navigate("/login");
  };

  const startStream = (id: string) => {
    sourceRef.current?.close();
    const source = new EventSource(applicationsService.streamUrl(id), { withCredentials: true });
    sourceRef.current = source;
    source.onmessage = (e) => {
      try {
        const data = JSON.parse(e.data) as { status: ApplicationStatus };
        setStatus(data.status);
        if (data.status === "Completed" || data.status === "Failed") {
          source.close();
        }
      } catch {
        // ignore malformed event
      }
    };
    source.onerror = () => {
      source.close();
      setStatus((prev) => (prev === "Completed" ? prev : "Failed"));
    };
  };

  const handleSubmit = async () => {
    if (!formValid) return;
    setSubmitting(true);
    setStatus("Pending");
    try {
      const res = await applicationsService.create({
        jobTitle: jobTitle.trim(),
        companyName: companyName.trim(),
        jobDescription: jobDesc,
      });
      setApplicationId(res.applicationId);
      startStream(res.applicationId);
    } catch (err) {
      const e = err as { status?: number; message?: string };
      if (e.status === 401) {
        handleAuthError();
        return;
      }
      toast({
        title: "Submission failed",
        description: e.message || "Please try again.",
        variant: "destructive",
      });
      setStatus(null);
    } finally {
      setSubmitting(false);
    }
  };

  const resetAll = () => {
    sourceRef.current?.close();
    sourceRef.current = null;
    if (previewUrl) URL.revokeObjectURL(previewUrl);
    setPreviewUrl(null);
    setPreviewOpen(false);
    setApplicationId(null);
    setStatus(null);
    setJobTitle("");
    setCompanyName("");
    setJobDesc("");
  };

  const handleDownload = async (kind: "resume" | "cover-letter") => {
    if (!applicationId) return;
    try {
      await applicationsService.download(applicationId, kind);
    } catch (err) {
      const e = err as { status?: number; message?: string };
      if (e.status === 401) return handleAuthError();
      if (e.status === 409) {
        toast({ title: "Documents not ready yet — please wait a moment." });
        return;
      }
      toast({
        title: "Download failed",
        description: e.message || "Please try again.",
        variant: "destructive",
      });
    }
  };

  const handleTogglePreview = async () => {
    if (!applicationId) return;
    if (previewOpen) {
      setPreviewOpen(false);
      return;
    }
    if (previewUrl) {
      setPreviewOpen(true);
      return;
    }
    setPreviewLoading(true);
    try {
      const res = await fetch(applicationsService.resumeViewUrl(applicationId), {
        credentials: "include",
      });
      if (res.status === 401) return handleAuthError();
      if (res.status === 409) {
        toast({ title: "Documents not ready yet — please wait a moment." });
        return;
      }
      if (!res.ok) throw new Error(`Preview failed (${res.status})`);
      const blob = await res.blob();
      const url = URL.createObjectURL(blob);
      setPreviewUrl(url);
      setPreviewOpen(true);
    } catch (err) {
      const e = err as { message?: string };
      toast({
        title: "Preview failed",
        description: e.message || "Please try again.",
        variant: "destructive",
      });
    } finally {
      setPreviewLoading(false);
    }
  };

  const inputsDisabled = status !== null && status !== "Failed";

  return (
    <DashboardLayout>
      <div className="w-full max-w-[720px] flex flex-col gap-8">
        {/* Header */}
        <div>
          <h1 className="text-2xl font-bold">New Application</h1>
          <p className="text-muted-foreground text-sm mt-1">
            Paste a job description and let AI tailor your resume instantly.
          </p>
        </div>

        {/* Form */}
        <div className="glass-card p-6 flex flex-col gap-5">
          <div>
            <label className="text-sm font-semibold mb-2 block">Job Title</label>
            <Input
              value={jobTitle}
              onChange={(e) => setJobTitle(e.target.value)}
              placeholder="e.g. Senior Product Designer"
              disabled={inputsDisabled}
            />
          </div>

          <div>
            <label className="text-sm font-semibold mb-2 block">Company Name</label>
            <Input
              value={companyName}
              onChange={(e) => setCompanyName(e.target.value)}
              placeholder="e.g. Stripe"
              disabled={inputsDisabled}
            />
          </div>

          <div>
            <label className="text-sm font-semibold mb-2 block">Job Description</label>
            <div className="relative">
              <Textarea
                value={jobDesc}
                onChange={(e) => setJobDesc(e.target.value)}
                rows={6}
                placeholder="Paste the full job description here (up to 20,000 characters)"
                disabled={inputsDisabled}
                className="min-h-[160px] resize-y pr-2 pb-7"
              />
              <div
                className={`absolute bottom-2 right-3 text-xs tabular-nums ${
                  descOver ? "text-destructive font-medium" : "text-muted-foreground"
                }`}
              >
                {descLen.toLocaleString()} / {MAX_DESC.toLocaleString()}
              </div>
            </div>
          </div>

          <Button
            variant="hero"
            size="lg"
            onClick={handleSubmit}
            disabled={!formValid || submitting || inputsDisabled}
            className="w-full"
          >
            {submitting ? (
              <><Loader2 className="h-5 w-5 animate-spin mr-2" /> Submitting…</>
            ) : (
              <>Generate Resume & Cover Letter <ArrowRight className="h-5 w-5 ml-2" /></>
            )}
          </Button>

          <div className="flex justify-center">
            <UsageBadge />
          </div>
        </div>

        {/* Status card */}
        {status && (
          <div className="glass-card p-6">
            <StatusRow status={status} />
            {status === "Failed" && (
              <div className="mt-4 flex flex-wrap items-center gap-3">
                <Button onClick={handleSubmit} disabled={submitting || !formValid}>
                  {submitting ? <><Loader2 className="h-4 w-4 mr-2 animate-spin" /> Retrying…</> : "Try Again"}
                </Button>
                <button
                  type="button"
                  onClick={resetAll}
                  className="text-xs text-muted-foreground hover:text-foreground underline-offset-2 hover:underline"
                >
                  Start over
                </button>
              </div>
            )}
          </div>
        )}

        {/* Document panel */}
        {status === "Completed" && applicationId && (
          <div className="glass-card p-6 flex flex-col gap-6 animate-in fade-in slide-in-from-bottom-2 duration-300">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-6">
              {/* Resume */}
              <div className="flex flex-col gap-3">
                <div className="text-sm font-semibold">Resume</div>
                <Button onClick={() => handleDownload("resume")} className="w-full">
                  <Download className="h-4 w-4 mr-2" /> Download PDF
                </Button>
                <Button variant="outline" onClick={handleTogglePreview} disabled={previewLoading} className="w-full">
                  {previewLoading ? (
                    <><Loader2 className="h-4 w-4 animate-spin mr-2" /> Loading…</>
                  ) : previewOpen ? (
                    <><X className="h-4 w-4 mr-2" /> Close Preview</>
                  ) : (
                    <><Eye className="h-4 w-4 mr-2" /> Preview</>
                  )}
                </Button>
              </div>

              {/* Cover Letter */}
              <div className="flex flex-col gap-3">
                <div className="text-sm font-semibold">Cover Letter</div>
                <Button onClick={() => handleDownload("cover-letter")} className="w-full">
                  <Download className="h-4 w-4 mr-2" /> Download DOCX
                </Button>
              </div>
            </div>

            {/* Inline preview */}
            <div
              className="overflow-hidden transition-all duration-300 ease-in-out"
              style={{ height: previewOpen && previewUrl ? 780 : 0 }}
            >
              {previewUrl && (
                <iframe
                  src={previewUrl}
                  width="100%"
                  height="780px"
                  style={{ border: "1px solid hsl(var(--border))", borderRadius: "8px" }}
                  title="Resume Preview"
                />
              )}
            </div>
          </div>
        )}
      </div>
    </DashboardLayout>
  );
}

function StatusRow({ status }: { status: ApplicationStatus }) {
  if (status === "Pending") {
    return (
      <div className="flex items-center gap-3">
        <span className="relative flex h-3 w-3">
          <span className="absolute inline-flex h-full w-full animate-ping rounded-full bg-muted-foreground/60" />
          <span className="relative inline-flex h-3 w-3 rounded-full bg-muted-foreground" />
        </span>
        <span className="text-sm text-muted-foreground">Queued — waiting for AI agent...</span>
      </div>
    );
  }
  if (status === "Processing") {
    return (
      <div className="flex items-center gap-3">
        <Loader2 className="h-4 w-4 animate-spin text-primary" />
        <span className="text-sm">AI is tailoring your resume...</span>
      </div>
    );
  }
  if (status === "Completed") {
    return (
      <div className="flex items-center gap-3">
        <CheckCircle2 className="h-5 w-5 text-green-500" />
        <span className="text-sm font-medium">Your documents are ready!</span>
      </div>
    );
  }
  return (
    <div className="flex items-center gap-3">
      <XCircle className="h-5 w-5 text-destructive" />
      <span className="text-sm font-medium">Something went wrong. Please try again.</span>
    </div>
  );
}
