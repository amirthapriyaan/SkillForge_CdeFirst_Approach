import { useEffect, useState } from 'react';
import { ArrowRight, BookOpen, CheckCircle2, Clock3, GraduationCap, Plus, ShieldCheck, Sparkles, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { courseApi } from '../api/courseApi';
import { adminApi } from '../api/adminApi';
import { categoryApi } from '../api/categoryApi';
import { getApiError } from '../utils/errors';
import { formatDate } from '../utils/format';
import { EmptyState, ErrorState, PageLoader, SectionHeading } from '../components/Feedback';
import CourseCard from '../components/CourseCard';
import Avatar from '../components/Avatar';

export default function Dashboard() {
  const { user, role } = useAuth();
  const [courses, setCourses] = useState([]);
  const [pending, setPending] = useState([]);
  const [categories, setCategories] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [version, setVersion] = useState(0);

  useEffect(() => {
    let active = true;
    async function load() {
      setLoading(true); setError('');
      try {
        if (role === 'Admin') {
          const rows = await adminApi.pendingTeachers();
          if (active) setPending(rows);
        } else {
          const [result, categoryRows] = await Promise.all([
            courseApi.list({ pageNumber: 1, pageSize: 4 }), categoryApi.list(),
          ]);
          if (active) { setCourses(result.items || []); setCategories(categoryRows || []); }
        }
      } catch (err) { if (active) setError(getApiError(err)); }
      finally { if (active) setLoading(false); }
    }
    load(); return () => { active = false; };
  }, [role, version]);

  if (loading) return <PageLoader label="Preparing your overview…" />;
  if (error) return <ErrorState message={error} onRetry={() => setVersion((value) => value + 1)} />;

  if (role === 'Admin') return <div className="page-stack">
    <SectionHeading eyebrow="ADMINISTRATOR WORKSPACE" title={`Welcome back, ${user?.fullName?.split(' ')[0] || 'Admin'}.`} description="Review teacher applications and keep the learning workspace running smoothly." action={<span className="date-chip">{formatDate(new Date())}</span>} />
    <section className="hero-panel hero-admin"><div className="hero-copy"><span className="hero-kicker"><ShieldCheck size={15} /> ADMIN CONTROL CENTRE</span><h2>Good systems start with<br /><em>great people.</em></h2><p>Review educator applications, verify professional profiles and help learners meet trusted instructors.</p><Link className="button button-light" to="/admin/teachers">Review applications <ArrowRight size={16} /></Link></div><div className="hero-visual hero-visual-admin"><div className="hero-orbit orbit-one" /><div className="hero-orbit orbit-two" /><div className="hero-visual-icon"><Users size={68} strokeWidth={1.2} /></div><span className="floating-chip"><span className="live-dot" /> Review queue</span></div></section>
    <div className="stats-grid stats-grid-three"><Stat icon={Users} label="Pending applications" value={pending.length} note="Awaiting your review" tone="amber" /><Stat icon={CheckCircle2} label="Review workflow" value="Active" note="Approval controls ready" tone="green" /><Stat icon={ShieldCheck} label="Your access" value="Administrator" note="Full review permissions" tone="violet" /></div>
    <section className="section-block"><div className="section-title-row"><div><div className="eyebrow">ACTION REQUIRED</div><h2>Teacher applications</h2><p>Start with the most important reviews.</p></div><Link className="text-link" to="/admin/teachers">Open review queue <ArrowRight size={15} /></Link></div>
      {pending.length ? <div className="teacher-preview-grid">{pending.slice(0, 3).map((teacher) => <article className="teacher-preview" key={teacher.userId}><div className="teacher-preview-head"><Avatar name={teacher.fullName} size="lg" tone="mint" /><span className="status-pill status-pending">Pending</span></div><h3>{teacher.fullName}</h3><p>{teacher.specialization}</p><div className="teacher-preview-meta"><span>{teacher.department}</span><span>{teacher.yearsOfExperience} yrs experience</span></div><Link to="/admin/teachers" className="course-open">Review profile <ArrowRight size={15} /></Link></article>)}</div> : <EmptyState title="You're all caught up" message="There are no teacher applications waiting for review." />}</section>
  </div>;

  const teacher = role === 'Teacher';
  const countLabel = teacher ? 'Courses in your library' : 'Courses available';
  return <div className="page-stack">
    <SectionHeading eyebrow={teacher ? 'TEACHING WORKSPACE' : 'LEARNING WORKSPACE'} title={`Good ${greeting()}, ${user?.fullName?.split(' ')[0] || 'there'}.`} description={teacher ? 'Build clear, practical learning experiences for your students.' : 'A little progress every day adds up. Find your next skill to build.'} action={<span className="date-chip">{formatDate(new Date())}</span>} />
    <section className={`hero-panel ${teacher ? 'hero-teacher' : 'hero-student'}`}><div className="hero-copy"><span className="hero-kicker"><Sparkles size={15} /> {teacher ? 'CREATE • CURATE • SHARE' : 'YOUR NEXT CHAPTER STARTS HERE'}</span><h2>{teacher ? <>Shape knowledge.<br /><em>Inspire what’s next.</em></> : <>Learn something<br /><em>that moves you forward.</em></>}</h2><p>{teacher ? 'Turn your expertise into structured courses that make complex topics feel achievable.' : 'Explore practical courses in software development, data, databases and more.'}</p><Link className="button button-light" to={teacher ? '/courses/new' : '/courses'}>{teacher ? 'Create a course' : 'Explore the catalogue'} <ArrowRight size={16} /></Link></div><div className="hero-visual"><div className="hero-orbit orbit-one" /><div className="hero-orbit orbit-two" /><div className="hero-visual-icon"><GraduationCap size={76} strokeWidth={1.1} /></div><span className="floating-chip"><span className="live-dot" /> {teacher ? 'Teaching studio' : 'Learning in motion'}</span><span className="floating-stat"><strong>{categories.length}</strong><small>subject areas</small></span></div></section>
    <div className="stats-grid"><Stat icon={BookOpen} label={countLabel} value={courses.length} note={teacher ? 'Recently updated courses' : 'Showing your latest matches'} tone="green" /><Stat icon={GraduationCap} label="Subject areas" value={categories.length} note="Explore different disciplines" tone="violet" /><Stat icon={Clock3} label="Learning time" value={courses.reduce((sum, item) => sum + Number(item.durationHours || 0), 0)} note="Hours across this selection" tone="amber" /></div>
    <section className="section-block"><div className="section-title-row"><div><div className="eyebrow">{teacher ? 'YOUR CONTENT' : 'KEEP EXPLORING'}</div><h2>{teacher ? 'Recently updated courses' : 'Picked for your progress'}</h2><p>{teacher ? 'A quick view of your course library.' : 'Discover published learning paths available to you.'}</p></div><Link className="text-link" to="/courses">View all courses <ArrowRight size={15} /></Link></div>
      {courses.length ? <div className="course-grid">{courses.map((course) => <CourseCard key={course.courseId} course={course} role={role} currentUserId={user?.userId} />)}</div> : <EmptyState title="Your course space is ready" message={teacher ? 'Create your first course and it will appear here.' : 'There are no published courses yet. Check back soon.'} action={teacher && <Link to="/courses/new" className="button button-primary"><Plus size={16} /> Create your first course</Link>} />}</section>
  </div>;
}

function greeting() { const hour = new Date().getHours(); return hour < 12 ? 'morning' : hour < 18 ? 'afternoon' : 'evening'; }
function Stat({ icon: Icon, label, value, note, tone }) { return <article className="stat-card"><span className={`stat-icon stat-${tone}`}><Icon size={20} /></span><div className="stat-copy"><span>{label}</span><strong>{value}</strong><small>{note}</small></div></article>; }
