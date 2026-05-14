import { useUsageStatus } from "@/hooks/useUsageStatus";
import { Zap, ZapOff } from "lucide-react";

export function UsageBadge() {
  const { data, isLoading } = useUsageStatus();

  if (isLoading || !data) return null;

  const exhausted = data.remaining === 0;

  return (
    <div
      className={`
        inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-xs font-medium
        whitespace-nowrap shrink-0
        ${exhausted
          ? "border-destructive/30 bg-destructive/10 text-destructive"
          : "border-muted-foreground/20 bg-muted text-muted-foreground"
        }
      `}
      aria-live="polite"
    >
      {exhausted ? (
        <>
          <ZapOff className="h-3 w-3 shrink-0" aria-hidden="true" />
          <span className="truncate">Daily limit reached — resets at midnight UTC</span>
        </>
      ) : (
        <>
          <Zap className="h-3 w-3 shrink-0" aria-hidden="true" />
          <span className="truncate">
            {data.remaining} of {data.dailyLimit} remaining today
          </span>
        </>
      )}
    </div>
  );
}
