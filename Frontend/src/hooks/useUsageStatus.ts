import { useQuery } from "@tanstack/react-query";
import { getTodayUsage, type UsageStatus } from "@/api/usage";

export function useUsageStatus() {
  return useQuery<UsageStatus>({
    queryKey: ["usage", "today"],
    queryFn: getTodayUsage,
    staleTime: 30_000,
  });
}
