using AutoMapper;
using DalEntity = Paperless.RestAPI.Models.Document;
using BlEntity = Paperless.RestAPI.BL.Entities.Document;
using DalTag = Paperless.RestAPI.Models.Tag;
using BlTag = Paperless.RestAPI.BL.Entities.Tag;
namespace Paperless.RestAPI.BL.Mappers
{
    // Configures AutoMapper to map between Data Access Layer (DAL) and Business Logic (BL) objects.
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Defines a two-way mapping between the BL document entity and the DAL document model.
            // This allows AutoMapper to convert objects in both directions.
            CreateMap<BlEntity, DalEntity>();

            CreateMap<DalEntity, BlEntity>();

            CreateMap<DalTag, BlTag>().ReverseMap();
        }
    }
}
