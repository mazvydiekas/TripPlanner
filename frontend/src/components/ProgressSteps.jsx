import styles from './ProgressSteps.module.css'

// Live list of the agent's progress messages: done ones ticked, the last one pulses
function ProgressSteps({ steps }) {
  return (
    <ol className={styles.steps} aria-live="polite">
      {steps.length === 0 && <li className={`${styles.step} ${styles.current}`}>Starting…</li>}
      {steps.map((text, i) => (
        <li key={i} className={`${styles.step} ${i === steps.length - 1 ? styles.current : ''}`}>
          {text}
        </li>
      ))}
    </ol>
  )
}

export default ProgressSteps
