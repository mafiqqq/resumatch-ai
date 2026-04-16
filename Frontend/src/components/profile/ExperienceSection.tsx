import { useState, useEffect } from "react";
import { Button } from "@/components/ui/button";
import { Plus, X, Save, Loader2 } from "lucide-react";
import { toast } from "@/hooks/use-toast";
import { profileService, type WorkExperienceDto } from "@/services/profileService";

interface Props {
  initialExperiences: WorkExperienceDto[];
  onRefresh: () => void;
}

const months = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"];

export default function ExperienceSection({ initialExperiences, onRefresh }: Props) {
  const [experiences, setExperiences] = useState<WorkExperienceDto[]>(initialExperiences);
  const [savingId, setSavingId] = useState<string | null>(null);

  useEffect(() => {
    setExperiences(initialExperiences);
  }, [initialExperiences]);

  const updateField = (id: string, field: string, value: any) => {
    setExperiences((prev) => prev.map((e) => (e.id === id ? { ...e, [field]: value } : e)));
  };

  const updateBullet = (id: string, idx: number, value: string) => {
    setExperiences((prev) =>
      prev.map((e) =>
        e.id === id ? { ...e, bulletPoints: e.bulletPoints.map((b, i) => (i === idx ? value : b)) } : e
      )
    );
  };

  const addBullet = (id: string) => {
    setExperiences((prev) =>
      prev.map((e) => (e.id === id ? { ...e, bulletPoints: [...e.bulletPoints, ""] } : e))
    );
  };

  const removeBullet = (id: string, idx: number) => {
    setExperiences((prev) =>
      prev.map((e) => (e.id === id ? { ...e, bulletPoints: e.bulletPoints.filter((_, i) => i !== idx) } : e))
    );
  };

  const addNew = () => {
    setExperiences((prev) => [
      ...prev,
      {
        id: `new-${Date.now()}`,
        jobTitle: "",
        companyName: "",
        bulletPoints: [""],
        startMonth: 1,
        startYear: new Date().getFullYear(),
        endMonth: null,
        endYear: null,
        isCurrent: false,
      },
    ]);
  };

  const handleSave = async (exp: WorkExperienceDto) => {
    setSavingId(exp.id);
    const payload = {
      jobTitle: exp.jobTitle,
      companyName: exp.companyName,
      bulletPoints: exp.bulletPoints.filter(Boolean),
      startMonth: exp.startMonth,
      startYear: exp.startYear,
      endMonth: exp.isCurrent ? null : exp.endMonth,
      endYear: exp.isCurrent ? null : exp.endYear,
      isCurrent: exp.isCurrent,
    };
    try {
      if (exp.id.startsWith("new-")) {
        const created = await profileService.createExperience(payload);
        setExperiences((prev) => prev.map((e) => (e.id === exp.id ? created : e)));
      } else {
        await profileService.updateExperience(exp.id, payload);
      }
      toast({ title: "Saved successfully", description: "Work experience updated." });
    } catch (e: any) {
      toast({ title: "Error", description: e.message, variant: "destructive" });
    } finally {
      setSavingId(null);
    }
  };

  const handleDelete = async (id: string) => {
    if (id.startsWith("new-")) {
      setExperiences((prev) => prev.filter((e) => e.id !== id));
      return;
    }
    try {
      await profileService.deleteExperience(id);
      setExperiences((prev) => prev.filter((e) => e.id !== id));
      toast({ title: "Deleted", description: "Experience removed." });
    } catch (e: any) {
      toast({ title: "Error", description: e.message, variant: "destructive" });
    }
  };

  const currentYear = new Date().getFullYear();
  const years = Array.from({ length: 30 }, (_, i) => currentYear - i);

  return (
    <div className="glass-card p-4 sm:p-6">
      <div className="flex items-center justify-between mb-4">
        <label className="text-sm font-semibold">Work Experience</label>
        <Button variant="ghost" size="sm" onClick={addNew}>
          <Plus className="h-4 w-4 mr-1" /> Add
        </Button>
      </div>
      <div className="space-y-6">
        {experiences.length === 0 && (
          <p className="text-center py-8 text-muted-foreground text-sm">No experience entries yet.</p>
        )}
        {experiences.map((exp) => (
          <div key={exp.id} className="bg-muted/30 rounded-xl p-3 sm:p-4 border border-border/30">
            {/* Title row */}
            <div className="flex flex-col sm:flex-row gap-3 mb-3">
              <input
                value={exp.jobTitle}
                onChange={(e) => updateField(exp.id, "jobTitle", e.target.value)}
                placeholder="Job Title"
                className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50"
              />
              <input
                value={exp.companyName}
                onChange={(e) => updateField(exp.id, "companyName", e.target.value)}
                placeholder="Company"
                className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50"
              />
            </div>

            {/* Dates row */}
            <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-5 gap-2 mb-3">
              <select value={exp.startMonth} onChange={(e) => updateField(exp.id, "startMonth", +e.target.value)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                {months.map((m, i) => <option key={i} value={i + 1}>{m}</option>)}
              </select>
              <select value={exp.startYear} onChange={(e) => updateField(exp.id, "startYear", +e.target.value)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                {years.map((y) => <option key={y} value={y}>{y}</option>)}
              </select>
              {!exp.isCurrent && (
                <>
                  <select value={exp.endMonth ?? ""} onChange={(e) => updateField(exp.id, "endMonth", e.target.value ? +e.target.value : null)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                    <option value="">End Mo</option>
                    {months.map((m, i) => <option key={i} value={i + 1}>{m}</option>)}
                  </select>
                  <select value={exp.endYear ?? ""} onChange={(e) => updateField(exp.id, "endYear", e.target.value ? +e.target.value : null)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                    <option value="">End Yr</option>
                    {years.map((y) => <option key={y} value={y}>{y}</option>)}
                  </select>
                </>
              )}
              <label className="flex items-center gap-2 text-sm text-muted-foreground col-span-2 sm:col-span-1">
                <input type="checkbox" checked={exp.isCurrent} onChange={(e) => updateField(exp.id, "isCurrent", e.target.checked)} className="rounded" />
                Current
              </label>
            </div>

            {/* Bullets */}
            <div className="space-y-2 mb-3">
              {exp.bulletPoints.map((bullet, idx) => (
                <div key={idx} className="flex gap-2">
                  <span className="text-muted-foreground text-sm mt-2">•</span>
                  <input
                    value={bullet}
                    onChange={(e) => updateBullet(exp.id, idx, e.target.value)}
                    placeholder="Describe an achievement…"
                    className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50"
                  />
                  <button onClick={() => removeBullet(exp.id, idx)} className="p-2 rounded-lg hover:bg-destructive/10 text-muted-foreground hover:text-destructive transition-colors">
                    <X className="h-3 w-3" />
                  </button>
                </div>
              ))}
              <Button variant="ghost" size="sm" onClick={() => addBullet(exp.id)} className="text-xs">
                <Plus className="h-3 w-3 mr-1" /> Add Bullet
              </Button>
            </div>

            {/* Actions */}
            <div className="flex justify-between items-center pt-2 border-t border-border/20">
              <button onClick={() => handleDelete(exp.id)} className="text-xs text-muted-foreground hover:text-destructive transition-colors">
                Delete
              </button>
              <Button variant="outline" size="sm" onClick={() => handleSave(exp)} disabled={savingId === exp.id}>
                {savingId === exp.id ? <Loader2 className="h-4 w-4 mr-1 animate-spin" /> : <Save className="h-4 w-4 mr-1" />}
                Save
              </Button>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
