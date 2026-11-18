using OpenMRSLite.Helpers;
using OpenMRSLite.Models.OpenMRS;
using System;
using System.Data.Common;
using System.Data.Entity;
using System.Linq;
using MySql.Data.Entity;

namespace OpenMRSLite.DAL
{
    [DbConfigurationType(typeof(MySqlEFConfiguration))]
    public class OpenMRSContext : DbContext
    {
        public DbSet<GlobalPropertyModel> GlobalProperty { get; set; }
        public DbSet<LocationAttributeModel> LocationAttributes { get; set; }
        public DbSet<IdGenSeqModel> IdGenerationSequences { get; set; }
        public DbSet<PersonModel> Persons { get; set; }
        public DbSet<PersonAttributeModel> PersonAttributes { get; set; }
        public DbSet<PersonAddressModel> PersonAddresses { get; set; }
        public DbSet<PersonNameModel> PersonNames { get; set; }
        public DbSet<PatientModel> Patients { get; set; }
        public DbSet<PatientIdentifierModel> PatientIdentifiers { get; set; }
        public DbSet<PatientProgramModel> PatientPrograms { get; set; }
        public DbSet<ObsModel> Obs { get; set; }
        public DbSet<OrderModel> Orders { get; set; }
        public DbSet<EncounterModel> Encounters { get; set; }
        public DbSet<EncounterProviderModel> EncounterProviders { get; set; }
        public DbSet<DrugObsProcessedModel> DrugObsProcess { get; set; }
        public DbSet<DrugOrderModel> DrugOrders { get; set; }
        public DbSet<DrugOrderProcessedModel> DrugOrderProcess { get; set; }
        public DbSet<VisitModel> Visits { get; set; }
        public DbSet<VisitAttributeModel> VisitAttributes { get; set; }
        public DbSet<PatientDetailModel> PatientDetails { get; set; }
        public DbSet<VisitDetailModel> VisitDetails { get; set; }

        public OpenMRSContext() : base()
        {

        }

        public OpenMRSContext(DbConnection existingConnection, bool contextOwnsConnection)
            :base(existingConnection, contextOwnsConnection)
        {

        }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }

        // Overrride SaveChanges for audit purpose
        public override int SaveChanges()
        {
            var addedEntities = ChangeTracker.Entries<OpenMRSBase>()
                .Where(x => x.State == EntityState.Added)
                .Select(x => x.Entity);

            var modifiedEntities = ChangeTracker.Entries<OpenMRSBase>()
                .Where(x => x.State == EntityState.Modified)
                .Select(x => x.Entity);

            var createdEntities = ChangeTracker.Entries<OpenMRSBaseCreate>()
               .Where(x => x.State == EntityState.Added)
               .Select(x => x.Entity);

            var now = DateTime.Now;

            var UserID = GlobalVars.UserID;
            foreach (var added in addedEntities)
            {
                var uuid = Guid.NewGuid();
                added.creator = UserID;
                added.date_created = now;
                added.changed_by = UserID;
                added.date_changed = now;
                added.uuid = uuid.ToString();
            }

            foreach (var modified in modifiedEntities)
            {
                modified.date_changed = now;
                modified.changed_by = UserID;
            }

            foreach (var added in createdEntities)
            {
                var uuid = Guid.NewGuid();
                added.creator = UserID;
                added.date_created = now;
                added.uuid = uuid.ToString();
            }

            return base.SaveChanges();
        }
    }
}
