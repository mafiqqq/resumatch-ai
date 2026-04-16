import { useState, useEffect } from "react";
import { Button } from "@/components/ui/button";
import { Plus, Save, Loader2, GraduationCap } from "lucide-react";
import { toast } from "@/hooks/use-toast";
import { profileService, type EducationDto } from "@/services/profileService";

interface Props {
  initialEducation: EducationDto[];
  onRefresh: () => void;
}

const months = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"];

export default function EducationSection({ initialEducation, onRefresh }: Props) {
  const [education, setEducation] = useState<EducationDto[]>(initialEducation);
  const [savingId, setSavingId] = useState<string | null>(null);

  useEffect(() => {
    setEducation(initialEducation);
  }, [initialEducation]);

  const updateField = (id: string, field: string, value: any) => {
    setEducation((prev) => prev.map((e) => (e.id === id ? { ...e, [field]: value } : e)));
  };

  const addNew = () => {
    setEducation((prev) => [
      ...prev,
      {
        id: `new-${Date.now()}`,
        programmeName: "",
        institutionName: "",
        startMonth: 1,
        startYear: new Date().getFullYear(),
        endMonth: null,
        endYear: null,
      },
    ]);
  };

  const handleSave = async (edu: EducationDto) => {
    setSavingId(edu.id);
    const payload = {
      programmeName: edu.programmeName,
      institutionName: edu.institutionName,
      startMonth: edu.startMonth,
      startYear: edu.startYear,
      endMonth: edu.endMonth,
      endYear: edu.endYear,
    };
    try {
      if (edu.id.startsWith("new-")) {
        const created = await profileService.createEducation(payload);
        setEducation((prev) => prev.map((e) => (e.id === edu.id ? created : e)));
      } else {
        await profileService.updateEducation(edu.id, payload);
      }
      toast({ title: "Saved successfully", description: "Education updated." });
    } catch (e: any) {
      toast({ title: "Error", description: e.message, variant: "destructive" });
    } finally {
      setSavingId(null);
    }
  };

  const handleDelete = async (id: string) => {
    if (id.startsWith("new-")) {
      setEducation((prev) => prev.filter((e) => e.id !== id));
      return;
    }
    try {
      await profileService.deleteEducation(id);
      setEducation((prev) => prev.filter((e) => e.id !== id));
      toast({ title: "Deleted", description: "Education removed." });
    } catch (e: any) {
      toast({ title: "Error", description: e.message, variant: "destructive" });
    }
  };

  const currentYear = new Date().getFullYear();
  const years = Array.from({ length: 30 }, (_, i) => currentYear - i);

  return (
    <div className="glass-card p-4 sm:p-6">
      <div className="flex items-center justify-between mb-4">
        <label className="text-sm font-semibold">Education</label>
        <Button variant="ghost" size="sm" onClick={addNew}>
          <Plus className="h-4 w-4 mr-1" /> Add
        </Button>
      </div>
      <div className="space-y-4">
        {education.length === 0 && (
          <div className="text-center py-8 text-muted-foreground">
            <GraduationCap className="h-10 w-10 mx-auto mb-3 opacity-40" />
            <p className="text-sm">No education entries yet. Click "Add" to get started.</p>
          </div>
        )}
        {education.map((edu) => (
          <div key={edu.id} className="bg-muted/30 rounded-xl p-3 sm:p-4 border border-border/30">
            <div className="grid grid-cols-1 md:grid-cols-2 gap-3 mb-3">
              <input
                value={edu.programmeName}
                onChange={(e) => updateField(edu.id, "programmeName", e.target.value)}
                placeholder="Programme (e.g. B.S. Computer Science)"
                className="bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50"
              />
              <input
                value={edu.institutionName}
                onChange={(e) => updateField(edu.id, "institutionName", e.target.value)}
                placeholder="Institution"
                className="bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50"
              />
            </div>
            <div className="grid grid-cols-2 md:grid-cols-4 gap-2 mb-3">
              <select value={edu.startMonth} onChange={(e) => updateField(edu.id, "startMonth", +e.target.value)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                {months.map((m, i) => <option key={i} value={i + 1}>{m}</option>)}
              </select>
              <select value={edu.startYear} onChange={(e) => updateField(edu.id, "startYear", +e.target.value)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                {years.map((y) => <option key={y} value={y}>{y}</option>)}
              </select>
              <select value={edu.endMonth ?? ""} onChange={(e) => updateField(edu.id, "endMonth", e.target.value ? +e.target.value : null)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                <option value="">End Mo</option>
                {months.map((m, i) => <option key={i} value={i + 1}>{m}</option>)}
              </select>
              <select value={edu.endYear ?? ""} onChange={(e) => updateField(edu.id, "endYear", e.target.value ? +e.target.value : null)} className="bg-muted/50 rounded-lg border border-border/50 px-2 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50">
                <option value="">End Yr</option>
                {years.map((y) => <option key={y} value={y}>{y}</option>)}
              </select>
            </div>
            <div className="flex justify-between items-center pt-2 border-t border-border/20">
              <button onClick={() => handleDelete(edu.id)} className="text-xs text-muted-foreground hover:text-destructive transition-colors">
                Delete
              </button>
              <Button variant="outline" size="sm" onClick={() => handleSave(edu)} disabled={savingId === edu.id}>
                {savingId === edu.id ? <Loader2 className="h-4 w-4 mr-1 animate-spin" /> : <Save className="h-4 w-4 mr-1" />}
                Save
              </Button>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
