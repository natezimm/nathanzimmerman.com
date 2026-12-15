import { Mail, MapPin, Send } from 'lucide-react';
import { toast } from 'sonner';
import { useState, useRef, useSyncExternalStore } from 'react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { Card, CardContent } from '@/components/ui/card';
import { SpotlightGroup } from '@/components/ui/spotlight-group';
import { SectionCaption } from '@/components/shared/SectionCaption';
import { ScrollReveal } from '@/components/ScrollReveal';

const MAX_NAME_LENGTH = 100;
const MAX_EMAIL_LENGTH = 254;
const MAX_MESSAGE_LENGTH = 2000;
const SUBMIT_COOLDOWN_MS = 30000;

const noUpdates = () => () => {};

const sanitizeInput = (input: string): string => {
  return input.replace(/[<>]/g, '').trim();
};

const Contact = () => {
  const [formData, setFormData] = useState({
    name: '',
    email: '',
    message: '',
  });
  const [isSubmitting, setIsSubmitting] = useState(false);
  // The form is in the prerendered HTML. Until React has taken it over, a submit would be the browser's
  // own, so the button stays disabled until then (false in the prerender and during hydration).
  const ready = useSyncExternalStore(
    noUpdates,
    () => true,
    () => false
  );
  const lastSubmitTime = useRef<number>(0);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    const now = Date.now();
    if (now - lastSubmitTime.current < SUBMIT_COOLDOWN_MS) {
      const remainingSeconds = Math.ceil(
        (SUBMIT_COOLDOWN_MS - (now - lastSubmitTime.current)) / 1000
      );
      toast.error(
        `Please wait ${remainingSeconds} seconds before sending another message.`
      );
      return;
    }

    setIsSubmitting(true);

    try {
      const serviceId = import.meta.env.VITE_EMAILJS_SERVICE_ID;
      const templateId = import.meta.env.VITE_EMAILJS_TEMPLATE_ID;
      const publicKey = import.meta.env.VITE_EMAILJS_PUBLIC_KEY;

      if (!serviceId || !templateId || !publicKey) {
        toast.error(
          'Contact form is not configured. Please email me directly.'
        );
        setIsSubmitting(false);
        return;
      }

      const sanitizedName = sanitizeInput(formData.name).slice(
        0,
        MAX_NAME_LENGTH
      );
      const sanitizedEmail = sanitizeInput(formData.email).slice(
        0,
        MAX_EMAIL_LENGTH
      );
      const sanitizedMessage = sanitizeInput(formData.message).slice(
        0,
        MAX_MESSAGE_LENGTH
      );

      if (!sanitizedName || !sanitizedEmail || !sanitizedMessage) {
        toast.error('Please fill in all fields with valid content.');
        setIsSubmitting(false);
        return;
      }

      const currentDate = new Date().toLocaleDateString('en-US', {
        year: 'numeric',
        month: 'short',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        timeZoneName: 'short',
      });

      const templateParams = {
        fname: sanitizedName,
        femail: sanitizedEmail,
        message: sanitizedMessage,
        to_name: 'Nathan Zimmerman',
        date: currentDate,
      };

      // Loaded on send: EmailJS reads localStorage when its module loads, which throws when the visitor
      // blocks site data, and in the main bundle that would stop the whole site from starting.
      const { default: emailjs } = await import('@emailjs/browser');
      await emailjs.send(serviceId, templateId, templateParams, publicKey);

      lastSubmitTime.current = Date.now();
      toast.success(
        "Message sent! You'll receive a confirmation email shortly."
      );
      setFormData({ name: '', email: '', message: '' });
    } catch (error) {
      console.error('Form submission error:', error);
      toast.error(
        'Failed to send message. Please try again or email me directly.'
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>
  ) => {
    setFormData((prev) => ({
      ...prev,
      [e.target.name]: e.target.value,
    }));
  };

  return (
    <section
      id="contact"
      className="py-16 md:py-20 relative overflow-hidden scroll-mt-4"
    >
      {/* Background decoration */}
      <div className="absolute bottom-0 left-0 w-[600px] h-[600px] bg-blue-500/5 rounded-full blur-[120px] -translate-x-1/2 translate-y-1/2 pointer-events-none" />

      <div className="container px-4 mx-auto relative z-10">
        <div className="max-w-6xl mx-auto">
          <ScrollReveal className="text-center mb-16">
            <h2 className="text-4xl md:text-5xl font-bold mb-4 font-heading tracking-tight">
              Get In <span className="gradient-text">Touch</span>
            </h2>
            <p className="text-lg text-muted-foreground max-w-2xl mx-auto">
              I enjoy meeting new people and chatting about engineering or
              creative projects. Always happy to connect.
            </p>
          </ScrollReveal>

          <div className="grid md:grid-cols-2 gap-12">
            <ScrollReveal delay={0.1} className="space-y-8">
              <div>
                <SectionCaption command="./say-hello" className="mb-6" />
                <h3 className="text-2xl font-semibold mb-6">Let's Connect</h3>
                <p className="text-muted-foreground mb-8 text-lg leading-relaxed">
                  Have an idea or just want to say hello? Send a message — I’d
                  love to hear from you.
                </p>
              </div>

              <SpotlightGroup className="space-y-6">
                <Card className="spotlight-card hover:border-brand/40 transition-all duration-300 card-glow shadow-sm">
                  <CardContent className="flex items-center gap-4 p-6">
                    <div className="w-11 h-11 rounded-xl flex items-center justify-center border flex-shrink-0 text-sky-600 dark:text-sky-400 bg-sky-500/10 border-sky-500/20 shadow-[0_0_24px_-6px_rgba(56,189,248,0.55)]">
                      <Mail className="w-5 h-5" />
                    </div>
                    <div>
                      <h4 className="font-semibold mb-1 text-base text-foreground font-heading">
                        Email
                      </h4>
                      <a
                        href="mailto:nathan.a.zimmerman@gmail.com"
                        className="inline-block py-3 -my-3 text-muted-foreground hover:text-brand transition-colors text-sm font-mono"
                      >
                        nathan.a.zimmerman@gmail.com
                      </a>
                    </div>
                  </CardContent>
                </Card>

                <Card className="spotlight-card hover:border-brand/40 transition-all duration-300 card-glow shadow-sm">
                  <CardContent className="flex items-center gap-4 p-6">
                    <div className="w-11 h-11 rounded-xl flex items-center justify-center border flex-shrink-0 text-cyan-600 dark:text-cyan-400 bg-cyan-500/10 border-cyan-500/20 shadow-[0_0_24px_-6px_rgba(34,211,238,0.55)]">
                      <MapPin className="w-5 h-5" />
                    </div>
                    <div>
                      <h4 className="font-semibold mb-1 text-base text-foreground font-heading">
                        Location
                      </h4>
                      <p className="text-muted-foreground text-sm">
                        New Jersey
                      </p>
                    </div>
                  </CardContent>
                </Card>
              </SpotlightGroup>
            </ScrollReveal>

            <ScrollReveal delay={0.1}>
              {/* Form card, edged by the same gradient as the hero portrait */}
              <div className="relative overflow-hidden rounded-2xl p-[1.5px] bg-gradient-to-br from-sky-400/60 via-slate-200/90 to-slate-200/90 dark:from-sky-400/50 dark:via-white/15 dark:to-white/10 shadow-sm">
                <div className="relative rounded-[calc(1rem-1.5px)] bg-card text-card-foreground p-6 md:p-8">
                  {/* method="post": if the browser ever submits this itself, nothing goes into a URL. */}
                  <form
                    method="post"
                    onSubmit={handleSubmit}
                    className="space-y-6"
                  >
                    <div className="space-y-2">
                      <label htmlFor="name" className="text-sm font-medium">
                        Name
                      </label>
                      <Input
                        id="name"
                        name="name"
                        value={formData.name}
                        onChange={handleChange}
                        placeholder="Your name"
                        required
                        maxLength={MAX_NAME_LENGTH}
                        className="h-11 bg-background/60 border border-input focus-visible:border-primary focus-visible:ring-primary/40 transition-colors"
                      />
                    </div>

                    <div className="space-y-2">
                      <label htmlFor="email" className="text-sm font-medium">
                        Email
                      </label>
                      <Input
                        id="email"
                        name="email"
                        type="email"
                        value={formData.email}
                        onChange={handleChange}
                        placeholder="your.email@example.com"
                        required
                        maxLength={MAX_EMAIL_LENGTH}
                        className="h-11 bg-background/60 border border-input focus-visible:border-primary focus-visible:ring-primary/40 transition-colors"
                      />
                    </div>

                    <div className="space-y-2">
                      <label htmlFor="message" className="text-sm font-medium">
                        Message
                      </label>
                      <Textarea
                        id="message"
                        name="message"
                        value={formData.message}
                        onChange={handleChange}
                        placeholder="Tell me what you're working on or say hello!"
                        rows={6}
                        required
                        maxLength={MAX_MESSAGE_LENGTH}
                        className="bg-background/60 border border-input focus-visible:border-primary focus-visible:ring-primary/40 transition-colors resize-none"
                      />
                    </div>

                    <Button
                      type="submit"
                      size="lg"
                      disabled={!ready || isSubmitting}
                      className="group/send w-full bg-primary hover:bg-primary/90 text-primary-foreground shadow-lg shadow-sky-500/20 hover:shadow-sky-500/35 transition-all duration-300"
                    >
                      {isSubmitting ? 'Sending...' : 'Send Message'}
                      <Send className="w-4 h-4 ml-2 transition-transform duration-300 group-hover/send:translate-x-0.5 group-hover/send:-translate-y-0.5" />
                    </Button>
                  </form>
                </div>
              </div>
            </ScrollReveal>
          </div>
        </div>
      </div>
    </section>
  );
};

export default Contact;
