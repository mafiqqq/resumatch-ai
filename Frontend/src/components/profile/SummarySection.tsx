import { useState, useEffect } from "react";
import { Button } from "@/components/ui/button";
import { Save, Loader2 } from "lucide-react";
import { toast } from "@/hooks/use-toast";
import { profileService } from "@/services/profileService";

interface Props {
  profileId: string;
  initialSummary: string;
}

export default function SummarySection({ profileId, initialSummary }: Props) {
  const [summary, setSummary] = useState(initialSummary);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    setSummary(initialSummary);
  }, [initialSummary]);

  const handleSave = async () => {
    setSaving(true);
    try {
      await profileService.updateSummary(profileId, summary);
      toast({ title: "Saved successfully", description: "Professional summary updated." });
    } catch (e: any) {
      toast({ title: "Error", description: e.message, variant: "destructive" });
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="glass-card p-4 sm:p-6">
      <div className="flex items-center justify-between mb-3">
        <label className="text-sm font-semibold">Professional Summary</label>
        <Button variant="outline" size="sm" onClick={handleSave} disabled={saving}>
          {saving ? <Loader2 className="h-4 w-4 mr-1 animate-spin" /> : <Save className="h-4 w-4 mr-1" />}
          Save
        </Button>
      </div>
      <textarea
        value={summary}
        onChange={(e) => setSummary(e.target.value)}
        rows={4}
        className="w-full bg-muted/50 rounded-xl border border-border/50 p-3 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary/50 resize-none"
      />
    </div>
  );
}
