import { useEffect, useState } from 'react';
import { Search, SlidersHorizontal, Plus, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import { courseApi } from '../api/courseApi';
import { categoryApi } from '../api/categoryApi';
import { useAuth } from '../auth/AuthContext';
import { getApiError } from '../utils/errors';
import { EmptyState, ErrorState, PageLoader, SectionHeading } from '../components/Feedback';
import CourseCard from '../components/CourseCard';
import ConfirmDialog from '../components/ConfirmDialog';

export default function Courses() {
  const { role, user } = useAuth();
  const [rows, setRows] = useState([]); const [categories, setCategories] = useState([]);
  const [search, setSearch] = useState(''); const [query, setQuery] = useState('');
  const [categoryId, setCategoryId] = useState(''); const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1); const [loading, setLoading] = useState(true);
  const [error, setError] = useState(''); const [refresh, setRefresh] = useState(0);
  const [deleting, setDeleting] = useState(null); const [busy, setBusy] = useState(false);
  useEffect(() => { let live = true; categoryApi.list().then((data) => { if (live) setCategories(data || []); }).catch(() => {}); return () => { live = false; }; }, []);
  useEffect(() => { let live = true; setLoading(true); setError(''); courseApi.list({ pageNumber: page, pageSize: 9, search: query, categoryId }).then((data) => { if (live) { setRows(data.items || []); setTotalPages(data.totalPages || 1); } }).catch((err) => { if (live) setError(getApiError(err)); }).finally(() => { if (live) setLoading(false); }); return () => { live = false; }; }, [page, query, categoryId, refresh]);
  const runSearch = (event) => { event.preventDefault(); setPage(1); setQuery(search.trim()); };
  const remove = async () => { if (!deleting) return; setBusy(true); try { await courseApi.remove(deleting.courseId); setDeleting(null); setRefresh((value) => value + 1); } catch (err) { setError(getApiError(err)); setDeleting(null); } finally { setBusy(false); } };
  return <div className="page-stack"><SectionHeading eyebrow="COURSE CATALOGUE" title={role === 'Teacher' ? 'Your course library' : 'Explore courses'} description={role === 'Teacher' ? 'Create, refine and publish learning experiences.' : 'Browse practical learning paths by topic, level and duration.'} action={role === 'Teacher' && <Link to="/courses/new" className="button button-primary"><Plus size={17} /> Create course</Link>} />
    <section className="filter-panel"><form className="search-field" onSubmit={runSearch}><Search size={18} /><input aria-label="Search courses" placeholder="Search by title, code or topic…" value={search} onChange={(event) => setSearch(event.target.value)} /><button className="button button-primary" type="submit">Search</button></form><label className="filter-select"><SlidersHorizontal size={17} /><span className="sr-only">Filter by category</span><select aria-label="Filter by category" value={categoryId} onChange={(event) => { setCategoryId(event.target.value); setPage(1); }}><option value="">All subject areas</option>{categories.map((item) => <option key={item.categoryId} value={item.categoryId}>{item.categoryName}</option>)}</select></label>{(query || categoryId) && <button className="clear-filter" onClick={() => { setSearch(''); setQuery(''); setCategoryId(''); setPage(1); }} type="button"><X size={14} /> Clear filters</button>}</section>
    {loading ? <PageLoader label="Finding courses for you…" /> : error ? <ErrorState message={error} onRetry={() => setRefresh((value) => value + 1)} /> : rows.length ? <><div className="results-caption"><span><strong>{rows.length}</strong> courses on this page</span><span>Page {page} of {totalPages}</span></div><div className="course-grid">{rows.map((course) => <CourseCard key={course.courseId} course={course} role={role} currentUserId={user?.userId} onDelete={role === 'Teacher' && Number(course.createdByUserId) === Number(user?.userId) ? setDeleting : undefined} />)}</div>{totalPages > 1 && <nav className="pagination" aria-label="Course pages"><button className="button button-secondary" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button><span>Page {page} / {totalPages}</span><button className="button button-secondary" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button></nav>}</> : <EmptyState title={query || categoryId ? 'No matching courses' : 'No courses available yet'} message={query || categoryId ? 'Try a different search term or remove a filter.' : role === 'Teacher' ? 'Create a course to start building your library.' : 'Published courses will appear here when they become available.'} action={role === 'Teacher' && <Link to="/courses/new" className="button button-primary"><Plus size={16} /> Create course</Link>} />}
    <ConfirmDialog open={Boolean(deleting)} title="Delete this course?" message={`“${deleting?.title}” will be permanently removed. This action cannot be undone.`} confirmLabel="Delete course" danger busy={busy} onConfirm={remove} onClose={() => !busy && setDeleting(null)} />
  </div>;
}
