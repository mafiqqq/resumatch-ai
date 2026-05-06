import { useEffect, useState } from "react";
import {
  applicationsService,
  type JobApplicationListItem,
  type JobApplicationDetail,
} from "@/services/applicationsService";
import { Skeleton } from "@/components/ui/skeleton";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { toast } from "@/hooks/use-toast";
import { Download, Mail, Eye, Loader2, Check, FileX, AlertCircle } from "lucide-react";
import { cn } from "@/lib/utils";

const STATUS_OPTIONS = [
  { value: "Application Sent", className: "bg-blue-500/15 text-blue-500 border-blue-500/40", dot: "bg-blue-500" },
  { value: "Resume Viewed", className: "bg-indigo-500/15 text-indigo-500 border-indigo-500/40", dot: "bg-indigo-500" },
  { value: "Phone Screen", className: "bg-amber-500/15 text-amber-500 border-amber-500/40", dot: "bg-amber-500" },
  { value: "Technical Interview", className: "bg-orange-500/15 text-orange-500 border-orange-500/40", dot: "bg-orange-500" },
  { value: "Final Round", className: "bg-purple-500/15 text-purple-500 border-purple-500/40", dot: "bg-purple-500" },
  { value: "Offer Received", className: "bg-green-500/15 text-green-500 border-green-500/40", dot: "bg-green-500" },
];

const statusClass = (status: string) =>
  STATUS_OPTIONS.find((s) => s.value === status)?.className ??
  "bg-blue-500/15 text-blue-500 border-blue-500/40";

const SAMPLE: JobApplicationListItem[] = [
  {
    id: "sample-1",
    jobTitle: "Senior Backend Engineer",
    companyName: "Grab",
    status: "Technical Interview",
    createdAt: new Date().toISOString(),
    jobDescription:
      "Grab is looking for a Senior Backend Engineer to design and scale our regional payments platform across Southeast Asia. You'll own services handling millions of transactions per day, mentor mid-level engineers, and partner with product to ship secure, low-latency APIs.",
  },
  {
    id: "sample-2",
    jobTitle: "Software Engineer",
    companyName: "Shopee",
    status: "Application Sent",
    createdAt: new Date().toISOString(),
    jobDescription:
      "Shopee is hiring a Software Engineer to join our marketplace team. You'll build customer-facing features in TypeScript and Go, collaborate with designers, and contribute to a platform serving hundreds of millions of buyers.",
  },
];

interface RowAction {
  type: "download-resume" | "download-cover" | null;
  id: string | null;
}

interface ViewingState {
  id: string;
  fallback?: JobApplicationListItem;
  detail: JobApplicationDetail | null;
  loading: boolean;
  error: string | null;
}

export default function RecentApplicationsList() {
  const [items, setItems] = useState<JobApplicationListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [savedFlash, setSavedFlash] = useState<string | null>(null);
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [action, setAction] = useState<RowAction>({ type: null, id: null });
  const [viewing, setViewing] = useState<ViewingState | null>(null);

  useEffect(() => {
    (async () => {
      try {
        const data = await applicationsService.list();
        setItems(data.length > 0 ? data : SAMPLE);
      } catch {
        setItems(SAMPLE);
      } finally {
        setLoading(false);
      }
    })();
  }, []);

  const handleStatusChange = async (item: JobApplicationListItem, status: string) => {
    const prev = item.status;
    setItems((curr) => curr.map((a) => (a.id === item.id ? { ...a, status } : a)));
    if (item.id.startsWith("sample-")) {
      setSavedFlash(item.id);
      setTimeout(() => setSavedFlash(null), 1200);
      return;
    }
    setUpdatingId(item.id);
    try {
      await applicationsService.updateStatus(item.id, status);
      setSavedFlash(item.id);
      setTimeout(() => setSavedFlash(null), 1200);
    } catch {
      setItems((curr) => curr.map((a) => (a.id === item.id ? { ...a, status: prev } : a)));
      toast({ title: "Failed to update status", variant: "destructive" });
    } finally {
      setUpdatingId(null);
    }
  };

  const handleDownload = async (item: JobApplicationListItem, kind: "resume" | "cover-letter") => {
    if (item.id.startsWith("sample-")) {
      toast({ title: "Sample data", description: "Create a real application to download files." });
      return;
    }
    setAction({ type: kind === "resume" ? "download-resume" : "download-cover", id: item.id });
    try {
      await applicationsService.download(item.id, kind);
    } catch (e) {
      const err = e as { status?: number };
      toast({
        title: "Download failed",
        description: err.status === 409 ? "File is not ready yet." : "Please try again.",
        variant: "destructive",
      });
    } finally {
      setAction({ type: null, id: null });
    }
  };

  const openViewer = async (item: JobApplicationListItem) => {
    // Sample rows: render inline without API call
    if (item.id.startsWith("sample-")) {
      setViewing({
        id: item.id,
        detail: {
          id: item.id,
          jobTitle: item.jobTitle ?? "Untitled",
          companyName: item.companyName ?? "Unknown company",
          jobDescription: item.jobDescription ?? "",
          status: item.status,
          createdAt: item.createdAt,
        },
        loading: false,
        error: null,
      });
      return;
    }
    setViewing({ id: item.id, fallback: item, detail: null, loading: true, error: null });
    try {
      const detail = await applicationsService.getById(item.id);
      setViewing((curr) => (curr && curr.id === item.id ? { ...curr, detail, loading: false } : curr));
    } catch (e) {
      const err = e as { message?: string };
      setViewing((curr) =>
        curr && curr.id === item.id
          ? { ...curr, loading: false, error: err.message || "Failed to load job description." }
          : curr,
      );
    }
  };

  const retryViewer = async () => {
    if (!viewing) return;
    const id = viewing.id;
    setViewing({ ...viewing, loading: true, error: null });
    try {
      const detail = await applicationsService.getById(id);
      setViewing((curr) => (curr && curr.id === id ? { ...curr, detail, loading: false } : curr));
    } catch (e) {
      const err = e as { message?: string };
      setViewing((curr) =>
        curr && curr.id === id
          ? { ...curr, loading: false, error: err.message || "Failed to load job description." }
          : curr,
      );
    }
  };

  if (loading) {
    return (
      <div className="space-y-3">
        {[0, 1, 2].map((i) => (
          <Skeleton key={i} className="h-20 w-full rounded-2xl" />
        ))}
      </div>
    );
  }

  if (items.length === 0) {
    return (
      <div className="glass-card p-10 text-center">
        <div className="mx-auto w-14 h-14 rounded-2xl bg-muted flex items-center justify-center mb-4">
          <FileX className="h-6 w-6 text-muted-foreground" />
        </div>
        <p className="font-medium text-sm">No applications yet. Create your first one!</p>
        <p className="text-xs text-muted-foreground mt-1">
          Tailored resumes and cover letters appear here once generated.
        </p>
      </div>
    );
  }

  const titleForViewing =
    viewing?.detail
      ? `${viewing.detail.jobTitle} — ${viewing.detail.companyName}`
      : viewing?.fallback
        ? `${viewing.fallback.jobTitle ?? "Untitled"} — ${viewing.fallback.companyName ?? "Unknown company"}`
        : "Job description";

  return (
    <>
      <div className="space-y-3">
        {items.map((item) => {
          const isUpdating = updatingId === item.id;
          const flashed = savedFlash === item.id;
          const currentStatus = STATUS_OPTIONS.find((s) => s.value === item.status)
            ? item.status
            : "Application Sent";
          return (
            <div
              key={item.id}
              className="glass-card p-4 sm:p-5 flex flex-col sm:flex-row sm:items-center gap-4 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-lg"
            >
              <div className="min-w-0 flex-1">
                <div className="font-semibold text-sm sm:text-base truncate">{item.jobTitle ?? "Untitled role"}</div>
                <div className="text-xs text-muted-foreground truncate mt-0.5">
                  {item.companyName ?? "Unknown company"}
                </div>
              </div>

              <div className="flex items-center gap-2 shrink-0">
                <Select
                  value={currentStatus}
                  onValueChange={(v) => handleStatusChange(item, v)}
                  disabled={isUpdating}
                >
                  <SelectTrigger
                    className={cn(
                      "h-8 rounded-full border text-xs font-semibold px-3 w-auto min-w-[160px] gap-2 cursor-pointer shadow-sm",
                      "transition-all hover:brightness-110 hover:shadow-md focus:ring-2 focus:ring-current/30",
                      "[&>svg]:opacity-90 [&>svg]:text-current [&>svg]:h-3.5 [&>svg]:w-3.5",
                      statusClass(item.status),
                    )}
                  >
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    {STATUS_OPTIONS.map((opt) => (
                      <SelectItem key={opt.value} value={opt.value} className="text-xs">
                        <span className={cn("inline-block w-2 h-2 rounded-full mr-2 align-middle", opt.dot)} />
                        {opt.value}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>

                <div className="w-4 h-4 flex items-center justify-center">
                  {isUpdating ? (
                    <Loader2 className="h-3.5 w-3.5 animate-spin text-muted-foreground" />
                  ) : flashed ? (
                    <Check className="h-3.5 w-3.5 text-green-500 animate-in fade-in zoom-in" />
                  ) : null}
                </div>
              </div>

              <div className="flex items-center gap-1 shrink-0">
                <IconButton
                  label="Download Resume"
                  onClick={() => handleDownload(item, "resume")}
                  loading={action.id === item.id && action.type === "download-resume"}
                >
                  <Download className="h-4 w-4" />
                </IconButton>
                <IconButton
                  label="Download Cover Letter"
                  onClick={() => handleDownload(item, "cover-letter")}
                  loading={action.id === item.id && action.type === "download-cover"}
                >
                  <Mail className="h-4 w-4" />
                </IconButton>
                <IconButton label="View Job Description" onClick={() => openViewer(item)}>
                  <Eye className="h-4 w-4" />
                </IconButton>
              </div>
            </div>
          );
        })}
      </div>

      <Dialog open={!!viewing} onOpenChange={(o) => !o && setViewing(null)}>
        <DialogContent className="sm:max-w-2xl rounded-2xl">
          <DialogHeader>
            <DialogTitle>{titleForViewing}</DialogTitle>
            <DialogDescription>Original job description submitted for this application.</DialogDescription>
          </DialogHeader>

          <div className="max-h-[55vh] min-h-[160px] overflow-y-auto rounded-xl bg-muted/40 border border-border/40 p-4 text-sm whitespace-pre-wrap">
            {viewing?.loading && (
              <div className="space-y-2">
                <Skeleton className="h-3 w-3/4" />
                <Skeleton className="h-3 w-full" />
                <Skeleton className="h-3 w-5/6" />
                <Skeleton className="h-3 w-2/3" />
                <Skeleton className="h-3 w-full" />
              </div>
            )}

            {viewing?.error && !viewing.loading && (
              <div className="flex flex-col items-center text-center gap-3 py-8">
                <AlertCircle className="h-8 w-8 text-destructive" />
                <div>
                  <p className="text-sm font-medium">Couldn't load job description</p>
                  <p className="text-xs text-muted-foreground mt-1">{viewing.error}</p>
                </div>
                <Button size="sm" variant="outline" onClick={retryViewer} className="rounded-full">
                  Try Again
                </Button>
              </div>
            )}

            {!viewing?.loading && !viewing?.error && (
              <>{viewing?.detail?.jobDescription || "No job description was saved for this application."}</>
            )}
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setViewing(null)} className="rounded-full">
              Close
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}

function IconButton({
  label,
  onClick,
  loading,
  children,
}: {
  label: string;
  onClick: () => void;
  loading?: boolean;
  children: React.ReactNode;
}) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <button
          type="button"
          onClick={onClick}
          disabled={loading}
          className="h-9 w-9 rounded-lg flex items-center justify-center text-muted-foreground hover:text-primary hover:bg-primary/10 transition-colors disabled:opacity-60"
          aria-label={label}
        >
          {loading ? <Loader2 className="h-4 w-4 animate-spin" /> : children}
        </button>
      </TooltipTrigger>
      <TooltipContent>{label}</TooltipContent>
    </Tooltip>
  );
}
