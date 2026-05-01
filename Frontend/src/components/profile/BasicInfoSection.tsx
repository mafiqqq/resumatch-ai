import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Lock, Loader2, Save } from "lucide-react";
import { toast } from "@/hooks/use-toast";
import { profileService } from "@/services/profileService";

interface Props {
  initialFullName: string;
  initialEmail: string;
  initialPhone: string;
}

export default function BasicInfoSection({ initialFullName, initialEmail, initialPhone }: Props) {
  const [fullName, setFullName] = useState(initialFullName);
  const [phone, setPhone] = useState(initialPhone);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    setFullName(initialFullName);
    setPhone(initialPhone);
  }, [initialFullName, initialPhone]);

  const handleSave = async () => {
    setSaving(true);
    try {
      await profileService.updateBasicInfo({ fullName, email: initialEmail, phone });
      toast({ title: "Profile updated successfully." });
    } catch {
      toast({
        title: "Error",
        description: "Failed to update profile. Please try again.",
        variant: "destructive",
      });
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="glass-card p-5 sm:p-6">
      <div className="mb-5">
        <h2 className="text-base font-semibold">Basic Information</h2>
        <p className="text-xs text-muted-foreground mt-1">Your personal details used across all generated documents.</p>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div>
          <label className="text-xs font-medium text-muted-foreground mb-1.5 block">Full Name</label>
          <Input
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            placeholder="Your full name"
            className="rounded-xl h-11"
          />
        </div>

        <div>
          <label className="text-xs font-medium text-muted-foreground mb-1.5 block">Email</label>
          <div className="relative">
            <Input
              value={initialEmail}
              readOnly
              disabled
              className="rounded-xl h-11 pr-9 bg-muted/50 cursor-not-allowed"
            />
            <Lock className="h-3.5 w-3.5 text-muted-foreground absolute right-3 top-1/2 -translate-y-1/2" />
          </div>
          <p className="text-[11px] text-muted-foreground mt-1 flex items-center gap-1">
            <Lock className="h-3 w-3" /> Cannot be changed
          </p>
        </div>

        <div className="sm:col-span-2">
          <label className="text-xs font-medium text-muted-foreground mb-1.5 block">Phone Number</label>
          <Input
            value={phone}
            onChange={(e) => setPhone(e.target.value)}
            placeholder="+1 555 000 0000"
            className="rounded-xl h-11"
          />
        </div>
      </div>

      <div className="flex justify-end mt-5">
        <Button onClick={handleSave} disabled={saving} className="rounded-full px-6">
          {saving ? <Loader2 className="h-4 w-4 mr-2 animate-spin" /> : <Save className="h-4 w-4 mr-2" />}
          Save Changes
        </Button>
      </div>
    </div>
  );
}
