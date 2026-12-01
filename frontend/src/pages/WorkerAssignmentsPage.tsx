import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { assignmentApi } from '../api/endpoints';
import AssignmentCard from '../components/AssignmentCard';
import { ErrorBox } from '../components/ui';

export default function WorkerAssignmentsPage() {
  const { t } = useTranslation();
  const assignments = useQuery({ queryKey: ['my-assignments'], queryFn: assignmentApi.mine });

  return (
    <>
      <div className="page-head">
        <h1>{t('worker.title')}</h1>
        <button className="secondary small" onClick={() => assignments.refetch()}>
          {t('common.refresh')}
        </button>
      </div>
      <ErrorBox error={assignments.error} />
      {assignments.data?.length === 0 && <p className="muted">{t('worker.empty')}</p>}
      <div className="stack">
        {assignments.data?.map((a) => (
          <AssignmentCard key={a.id} assignment={a} viewer="Worker" onChanged={() => assignments.refetch()} />
        ))}
      </div>
    </>
  );
}
